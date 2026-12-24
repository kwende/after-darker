using AfterDarker.Core.Win16;
using AfterDarker.Core.X86;
using UnicornEngine.Const;

namespace AfterDarker.Runtime;

/// <summary>Bounded data segments for host services invoked between CPU slices.</summary>
/// <remarks>GDTR never changes after Install. Each selector always uses the same 64 KiB range.
/// Only live pages are mapped. See docs/runtime-code-map.md.</remarks>
public sealed partial class SegmentedGuest
{
    internal const int DataSlotCount = 2048;
    internal const int DataByteBudget = 16 * 1024 * 1024;
    private const int SegmentBytes = 1 << 16;
    private const uint DataArenaBase = 0x01000000;
    private const uint DataArenaEnd = DataArenaBase + DataSlotCount * SegmentBytes;
    private const int FirstDataSelector = (MaximumSegments + 1) * DescriptorBytes;
    private readonly Stack<ushort> recycled = new(DataSlotCount);
    private int nextSlot, mappedDataBytes;

    private static int PageSpan(int length) => (length + PageBytes - 1) & ~(PageBytes - 1);

    ushort IGuestSegmentPool.Acquire(int bytes)
    {
        if (!installed) throw new InvalidOperationException("Install the GDT before acquiring data segments.");
        if (bytes is < 1 or > SegmentBytes) throw new ArgumentOutOfRangeException(nameof(bytes));
        int mappedBytes = PageSpan(bytes);
        if (mappedBytes > DataByteBudget - mappedDataBytes) return 0;

        bool reuse = recycled.TryPeek(out ushort selector);
        if (!reuse)
        {
            if (nextSlot == DataSlotCount) return 0;
            selector = checked((ushort)(FirstDataSelector + nextSlot * DescriptorBytes));
        }

        int slot = (selector - FirstDataSelector) / DescriptorBytes;
        uint start = DataArenaBase + (uint)(slot * SegmentBytes);
        byte[] descriptor = SegmentDescriptor16.Encode(start, (ushort)(bytes - 1), executable: false);
        engine.MemMap(start, mappedBytes, Common.UC_PROT_READ | Common.UC_PROT_WRITE);
        try
        {
            // Always clear new storage. The prior owner may have been a different-sized block.
            engine.MemWrite(start, new byte[bytes]);
            engine.MemWrite(GdtBase + selector, descriptor);
            if (reuse) RefreshDataRegisters(selector);
            regions.Add(selector, new(start, bytes, false));
        }
        catch
        {
            engine.MemWrite(GdtBase + selector, new byte[DescriptorBytes]);
            engine.MemUnmap(start, mappedBytes);
            throw;
        }
        if (reuse) recycled.Pop();
        else nextSlot++;
        mappedDataBytes += mappedBytes;
        return selector;
    }

    void IGuestSegmentPool.Release(ushort selector)
    {
        if (selector < FirstDataSelector || !regions.TryGetValue(selector, out Region? region))
            throw new InvalidOperationException($"No live data segment at {selector:X4}.");
        if (Get(X86.UC_X86_REG_SS) == selector)
            throw new InvalidOperationException("Cannot release the active guest stack.");

        int mappedBytes = PageSpan(region.Size);
        engine.MemWrite(GdtBase + selector, new byte[DescriptorBytes]);
        engine.MemUnmap(region.Base, mappedBytes);
        regions.Remove(selector);
        mappedDataBytes -= mappedBytes;
        recycled.Push(selector);
    }

    // Changing a GDT entry leaves cached descriptors intact. Reload aliases
    // still held by the guest before resuming with a possibly different limit.
    private void RefreshDataRegisters(ushort selector)
    {
        ReadOnlySpan<int> registers = [X86.UC_X86_REG_DS, X86.UC_X86_REG_ES, X86.UC_X86_REG_FS, X86.UC_X86_REG_GS];
        foreach (int register in registers)
            if (Get(register) == selector) Set(register, selector);
    }

    // Unicorn 2.1.3 can read beyond a data descriptor's inclusive limit in a
    // mapped page. Guard the requested extent for CPU loads/stores as well as
    // the host's checked reads/writes. Install before translating any guest code.
    private void InstallDataBoundsChecks()
    {
        engine.AddMemReadHook((_, address, bytes, _) => CheckDataAccess(address, bytes, false),
            this, DataArenaBase, DataArenaEnd - 1);
        engine.AddMemWriteHook((_, address, bytes, _, _) => CheckDataAccess(address, bytes, true),
            this, DataArenaBase, DataArenaEnd - 1);
    }

    private void CheckDataAccess(long address, int bytes, bool write)
    {
        long relative = address - DataArenaBase;
        ushort selector = (ushort)(FirstDataSelector + relative / SegmentBytes * DescriptorBytes);
        int offset = (int)(relative % SegmentBytes);
        if (regions.TryGetValue(selector, out Region? region) && bytes > 0 && offset <= region.Size - bytes)
            return;

        // As in the code hook, let the managed execution loop report failure.
        hookError ??= new InvalidOperationException(
            $"Invalid heap {(write ? "write" : "read")} at {selector:X4}:{offset:X4}, length {bytes}.");
        engine.EmuStop();
    }
}
