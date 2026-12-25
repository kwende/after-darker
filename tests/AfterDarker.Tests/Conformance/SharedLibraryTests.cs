using System.Buffers.Binary;
using AfterDarker.Core.AfterDark;
using AfterDarker.Core.Ne;
using AfterDarker.Core.Win16;
using AfterDarker.Runtime;
using AfterDarker.Tests.Fixtures;

namespace AfterDarker.Tests.Conformance;

[TestClass]
public sealed class SharedLibraryTests
{
    private sealed class Profile(byte[] file) : ModuleProfile<byte[]>
    {
        public override string Name => "Link fixture";
        public override int ExpectedInitializationInterrupts => 0;
        public override string Sha256 { get; } = LibraryFixture.Hash(file);
        public override (byte[], byte[]) CreateRecords(PlaybackOptions options) =>
            (AfterDarkHostContract.CreateSystemRecord(), new byte[0x22]);
        public override byte[] Observe(byte[] bytes) => bytes;
        public override ushort Instance(byte[] bytes) => Word(bytes, 0);
        public override ushort Compatibility(byte[] bytes) => Word(bytes, 4);
        public override void ValidateInitialized(byte[] state, PlaybackOptions options, ushort hostDataSelector, uint? lastReturnedTick)
        {
            Assert.AreEqual((ushort)4, Word(state, 10)); // Two BUMPs each from PREINITIALIZE and INITIALIZE.
        }
    }

    private static ushort Word(byte[] bytes, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(offset));

    [TestMethod]
    public void NestedLibrariesUsePrivateDataSharedPointersAndReverseShutdown()
    {
        var file = LibraryFixture.Build();
        var profile = new Profile(file);
        var helper = LibraryFixture.Library(dependency: "LEAF");
        var leaf = LibraryFixture.Library("LEAF");
        using var session = new AfterDarkSession<byte[]>(file, profile, libraries: [helper, leaf]);
        Assert.AreEqual((ushort)56, session.Caller);
        var state = session.Initialize().State;
        Assert.AreEqual((ushort)16, Word(state, 0));
        Assert.AreEqual((ushort)48, Word(state, 8)); // SAVER sees HELPER's DS, even after calls to LEAF.
        session.Blank();
        Assert.AreEqual((ushort)8, Word(session.DrawFrame().State, 10));
        session.Shutdown();
        session.Shutdown();
        var result = session.GetResult();
        var playback = session.GetPlaybackResult();
        Assert.IsTrue(playback.HasShutdownEvidence);
        Assert.IsFalse((playback with { GuestLibraries = ["HELPER", "LEAF"] }).HasShutdownEvidence);
        Assert.IsFalse((playback with { Phases = playback.Phases.SkipLast(1).ToArray() }).HasShutdownEvidence);
        CollectionAssert.AreEqual(new[] { "LEAF startup", "HELPER startup", "DLL startup", "PREINITIALIZE",
            "INITIALIZE", "BLANK", "DRAWFRAME", "CLOSE", "WEP", "HELPER WEP", "LEAF WEP" },
            result.Phases.Select(p => p.Name).ToArray());
        var allocations = result.Calls.Where(call => call.Binding.Implementation == Win16Imports.Handler.LocalAlloc).ToArray();
        CollectionAssert.AreEqual(new ushort[] { 32, 48, 16 }, allocations.Select(a => a.Before.Ds).ToArray());
        Assert.AreEqual(1, allocations.Select(a => a.Returned).Distinct().Count());
        Assert.AreNotEqual(0u, allocations[0].Returned);
        Assert.AreEqual(3, result.Calls.Count(c => c.Binding.Implementation == Win16Imports.Handler.LocalFree));
        Assert.AreEqual(0, result.LocalHeap!.Allocations.Count);
        Assert.AreEqual(0, result.OutstandingLocks);
        Assert.AreEqual(AfterDarkSession<byte[]>.SessionState.Closed, session.State);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void ShutdownChecksScreenDcOwnershipAfterLibraryWep(bool release)
    {
        var file = LibraryFixture.Build();
        var dll = LibraryFixture.Build("HELPER", "USER", releaseScreenDc: release);
        var helper = new GuestLibrary("HELPER", LibraryFixture.Hash(dll), dll);
        using var session = new AfterDarkSession<byte[]>(file, new Profile(file), libraries: [helper]);
        session.Initialize();
        session.Blank();
        var during = session.GetPlaybackResult();
        Assert.AreEqual(1, during.LiveScreenDcs);
        Assert.AreEqual(0, during.LiveMemoryDcs);
        if (release)
        {
            session.Shutdown();
            var closed = session.GetPlaybackResult();
            Assert.IsTrue(closed.HasShutdownEvidence);
            Assert.AreEqual(0, closed.LiveScreenDcs);
            Assert.AreEqual(1, closed.PeakScreenDcs);
        }
        else
        {
            var error = Assert.Throws<InvalidOperationException>(session.Shutdown);
            StringAssert.Contains(error.Message, "leaked guest screen DCs");
            Assert.AreEqual(AfterDarkSession<byte[]>.SessionState.Faulted, session.State);
        }
    }

    [TestMethod]
    public void FailureDoesNotStartConsumerOrReenterGuestForCleanup()
    {
        var file = LibraryFixture.Build();
        var calls = new List<string>();
        using var session = new AfterDarkSession<byte[]>(file, new Profile(file),
            libraries: [LibraryFixture.Library(failStartup: true)],
            diagnostics: new() { ImportCompleted = call => calls.Add(call.Phase) });
        var ex = Assert.Throws<InvalidOperationException>(() => session.Initialize());
        StringAssert.Contains(ex.Message, "HELPER startup");
        Assert.AreEqual(AfterDarkSession<byte[]>.SessionState.Faulted, session.State);
        Assert.Throws<InvalidOperationException>(session.Shutdown);
        session.Dispose();
        CollectionAssert.AreEqual(new[] { "HELPER startup", "HELPER startup" }, calls);
    }

    [TestMethod]
    public void PostmortemReadsAreCheckedAndConfinedToTheFaultedSession()
    {
        var file = LibraryFixture.Build();
        using var session = new AfterDarkSession<byte[]>(file, new Profile(file),
            libraries: [LibraryFixture.Library(failStartup: true)]);
        var start = new FarPointer16(session.Stack, 0);
        Assert.Throws<InvalidOperationException>(() => session.CopyFaultedDevicePixels(0x103));
        Assert.Throws<InvalidOperationException>(() => session.ReadFaultedMemory(start, 1));
        Assert.Throws<InvalidOperationException>(() => session.ReadFaultedPascalFrame(0));
        Assert.Throws<InvalidOperationException>(() => session.Initialize());
        byte[] copy = session.ReadFaultedMemory(start, 1);
        copy[0] ^= 0xFF;
        Assert.AreNotEqual(copy[0], session.ReadFaultedMemory(start, 1)[0]);
        Assert.Throws<InvalidOperationException>(() => session.ReadFaultedMemory(new(session.Stack, 0xFFFF), 2));
        Assert.Throws<InvalidOperationException>(() => session.ReadFaultedPascalFrame(1));
        session.Dispose();
        Assert.Throws<ObjectDisposedException>(() => session.CopyFaultedDevicePixels(0x103));
        Assert.Throws<ObjectDisposedException>(() => session.ReadFaultedMemory(start, 1));
        Assert.Throws<ObjectDisposedException>(() => session.ReadFaultedPascalFrame(0));
    }

    [TestMethod]
    public void DiagnosticTrapAddressesAreUniqueEvenForNamedSoundImports()
    {
        NeImport[] unknown = [new("AD_SND", null, "ADWGETSOUNDINFO"), new("USER", 65000, null)];
        Assert.Throws<NotSupportedException>(() => Win16Imports.BindImports(unknown, 0x30));
        var traps = Win16Imports.BindImports(unknown, 0x30, trapUnknown: true);
        Assert.AreNotEqual(traps[0].Address, traps[1].Address);
        Assert.IsTrue(traps.All(t => t.Implementation == Win16Imports.Handler.Unsupported && t.ArgumentBytes == null));
    }

    [TestMethod]
    public void LinkedKernelFlagsAreAConstantRatherThanACallTarget()
    {
        byte[] file = LibraryFixture.Build();
        var first = NeReader.Read(file).Relocations.First();
        int record = first.RecordFileOffset;
        file[record] = NeFormat.AddressTypes.Offset16;
        NeFixture.Word(file, record + 6, 178); // KERNEL!__WINFLAGS
        var linked = new GuestLinker(file, [LibraryFixture.Library()], true);
        var patch = linked.Root.Patches.Single(p => p.Relocation?.Import?.Ordinal == 178);
        Assert.AreEqual((ushort)0x0413, linked.WindowsFlags);
        Assert.AreEqual(linked.WindowsFlags, Word(patch.After, 0));
        Assert.IsFalse(linked.Bindings.Any(b => b.Import.Ordinal == 178));
    }

    [TestMethod]
    public void OnlyZeroInternalSelectorAddendsAreAcceptedAndNeverChained()
    {
        byte[] file = LibraryFixture.Build();
        var first = NeReader.Read(file).Relocations.First();
        int record = first.RecordFileOffset;
        file[record] = 2;
        file[record + 1] = 4; // additive internal
        NeFixture.Word(file, record + 4, 2); // target DGROUP
        int at = 0x600 + first.SourceOffset;
        NeFixture.Word(file, at, 0);
        var linked = new GuestLinker(file, [LibraryFixture.Library()], true);
        var patch = linked.Root.Patches.Single(p => p.Relocation?.Additive == true);
        Assert.AreEqual((ushort)16, Word(patch.After, 0));
        Assert.IsNull(patch.NextOffset);
        NeFixture.Word(file, at, 8);
        Assert.Throws<NotSupportedException>(() => new GuestLinker(file, [LibraryFixture.Library()], true));
    }

    [TestMethod]
    public void ExplicitDataRequiresOptInWithoutHeapOrSharedDataPrologues()
    {
        byte[] file = LibraryFixture.Build("HELPER", null);
        NeFixture.Word(file, 0x8C, 0x8000); // DLL, no automatic data
        NeFixture.Word(file, 0x8E, 0);
        var placements = NeLoadPlan.PlaceSegments(NeReader.Read(file));
        NeLoadPlan Prepare(bool allow) => NeLoadPlan.CreateWithImportResolver(file, placements,
            _ => new(0x38, 0x100), allowExplicitData: allow);
        Assert.Throws<NotSupportedException>(() => Prepare(true)); // Heap and prologues
        NeFixture.Word(file, 0x90, 0);
        Assert.Throws<NotSupportedException>(() => Prepare(true)); // Prologues
        file[0x182] = file[0x185] = 1; // Exported without shared-data flag
        Assert.Throws<NotSupportedException>(() => Prepare(false));
        Assert.AreEqual(2, Prepare(true).Segments.Count);
        var unverified = new GuestLibrary("HELPER", LibraryFixture.Hash(file), file);
        Assert.Throws<NotSupportedException>(() => new GuestLinker(LibraryFixture.Build(), [unverified], true));
    }

    [TestMethod]
    public void ExplicitInputsAreCheckedAndNeverSubstituted()
    {
        var file = LibraryFixture.Build();
        var bytes = LibraryFixture.Build("HELPER", null);
        Assert.Throws<InvalidDataException>(() => new GuestLibrary("HELPER", LibraryFixture.Hash(file), bytes));
        Assert.Throws<InvalidDataException>(() => new GuestLibrary("OTHER", LibraryFixture.Hash(bytes), bytes));
        var library = new GuestLibrary("helper", LibraryFixture.Hash(bytes), bytes);
        Array.Clear(bytes);
        var plan = new GuestLinker(file, [library], true);
        Assert.AreEqual(1, plan.Dependencies.Count);
        Assert.Throws<InvalidDataException>(() => new GuestLinker(file, [library, library], true));
        Assert.Throws<InvalidDataException>(() => new GuestLinker(file, [LibraryFixture.Library("EXTRA")], true));
        Assert.Throws<NotSupportedException>(() => new GuestLinker(file, [], true));
        Assert.Throws<NotSupportedException>(() => new GuestLinker(file, [LibraryFixture.Library(dependency: "HELPER")], true));
        // A missing ordinal in a supplied library must fail, even in diagnostic trap mode.
        var first = NeReader.Read(file).Relocations.First(r => r.Import?.Module == "HELPER");
        NeFixture.Word(file, first.RecordFileOffset + 6, 99);
        var ex = Assert.Throws<NotSupportedException>(() => new GuestLinker(file, [library], true, trapUnknown: true));
        StringAssert.Contains(ex.Message, "HELPER!#99");
    }
}
