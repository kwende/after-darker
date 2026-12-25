using AfterDarker.Core.Ne;
using AfterDarker.Core.Win16;

namespace AfterDarker.Runtime;

public partial class AfterDarkSession<TState>
{
    // The first half of the caller page belongs to MODULE. Leave two immutable
    // 32-byte stubs per library so Unicorn never has to run rewritten code.
    private const int LibraryCallers = 0x800, StubBytes = 32;
    private const ushort LibraryResult = 0x30;
    private sealed record LibraryCalls(LinkedLibrary Library, ushort Start, ushort StartEnd, ushort Wep, ushort WepEnd);
    private readonly List<LibraryCalls> dependencies = [];

    private void PrepareDependencies(IReadOnlyList<LinkedLibrary> libraries, byte[] callerBytes)
    {
        foreach (var library in libraries)
        {
            var image = library.Plan.Image;
            string name = library.Source.Name;
            if (image.Header.Startup is not NeAddress start || image.FindExport("WEP")?.Address is not NeAddress wep)
                throw new NotSupportedException($"{name} requires a DLL startup address and WEP export.");

            foreach (var segment in library.Plan.Segments)
                guest.Map(segment.Placement.Selector, segment.Placement.LinearBase, segment.Bytes, !segment.Source.IsData);
            int length = image.Header.HeapBytes;
            LocalHeapReservation? heap = length == 0 ? null :
                new(new(library.Instance, checked((ushort)(library.Data.Bytes.Length - length))), length);
            services.State.RegisterLibrary(GuestModuleFiles.ForLibrary(library), heap);

            ushort startAt = checked((ushort)(LibraryCallers + dependencies.Count * 2 * StubBytes));
            ushort wepAt = checked((ushort)(startAt + StubBytes));
            ushort startEnd = WriteCaller(callerBytes, startAt, library.Plan.ResolveCode(start), LibraryResult, null);
            ushort wepEnd = WriteCaller(callerBytes, wepAt, library.Plan.ResolveCode(wep), LibraryResult, null, WepSystemExit);
            if (startEnd > wepAt || wepEnd > wepAt + StubBytes)
                throw new InvalidOperationException("Library caller exceeded its reserved slot.");
            dependencies.Add(new(library, startAt, startEnd, wepAt, wepEnd));
            output.WriteLine($"   {name} {library.Source.Sha256} instance={library.Instance:X4}, {library.Plan.Segments.Count} segments");
        }
    }

    private void StartDependencies()
    {
        if (dependencies.Count == 0) return;
        foreach (var call in dependencies)
        {
            var library = call.Library;
            string name = library.Source.Name;
            ushort heap = library.Plan.Image.Header.HeapBytes;
            Win16RegisterConvention.SetUpPrologRegisters(guest, new(library.Instance, heap, Stack, EmptyStack));
            var phase = RunPhase($"{name} startup", call.Start, call.StartEnd, LibraryResult, library.Instance);
            if (phase.StoredAx == 0 || (heap != 0 && services.State.LocalHeapFor(library.Instance) is null))
                throw new InvalidOperationException($"{name} startup failed or did not initialize its local heap.");
            services.State.PublishLibrary(name, library.Instance);
        }
        // Restore the root's startup contract, including DI (HINSTANCE) and CX (heap size).
        Win16RegisterConvention.SetUpPrologRegisters(guest,
            new(libraryDataSelector, plan.Image.Header.HeapBytes, Stack, EmptyStack));
    }

    // Code selectors are unique across all images for the entire session. A DLL's
    // shared blocks must remain accessible to its own WEP, then retire with that image.
    private void ReleaseModuleBlocks(NeLoadPlan image) => services.State.Blocks.ReleaseModuleBlocks(
        image.Segments.Where(segment => !segment.Source.IsData).Select(segment => segment.Placement.Selector));

    // A local allocation lives inside its owner's DGROUP. Keep strict leak
    // detection unless the profile can identify the single surviving buffer.
    private void ReleaseFinalLocalBuffer()
    {
        if (services.State.LocalHeap is not { } heap ||
            heap.Snapshot().Allocations is not [{ Moveable: false, LockCount: 0 } block]) return;
        var data = guest.Read(new(libraryDataSelector, 0), automaticDataSegment.Bytes.Length);
        if (!profile.OwnsFinalLocalBuffer(block, data)) return;
        heap.Free(block.Handle);
        releasedAtUnload = block;
    }

    private void StopDependencies()
    {
        for (int i = dependencies.Count - 1; i >= 0; i--)
        {
            var call = dependencies[i];
            string name = call.Library.Source.Name;
            services.State.WithdrawLibrary(name);
            var phase = RunPhase($"{name} WEP", call.Wep, call.WepEnd, LibraryResult, HostData);
            if (phase.StoredAx != 1) throw new InvalidOperationException($"{name} WEP did not return success.");
            if (services.State.LocalHeapFor(call.Library.Instance)?.Snapshot().Allocations.Count > 0)
                throw new InvalidOperationException($"{name} leaked local heap allocations.");
            ReleaseModuleBlocks(call.Library.Plan);
        }
    }
}
