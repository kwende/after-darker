using AfterDarker.Core.Ne;
using AfterDarker.Core.Win16;
using AfterDarker.Tutorials.Fixtures;

namespace AfterDarker.Tests.Conformance;

public sealed partial class Win16ImportGatewayTests
{
    [TestMethod]
    public void SegmentLocksUseCallerDsOrAnExplicitSelectorAndReturnThroughAx()
    {
        using var setup = new Probe();
        var state = setup.Services.State;
        var bytes = RelocationDemo.Create();
        state.RegisterLibrary(new(Data, new NeResourceCatalog(bytes, NeReader.Read(bytes))), new(new(Data, 0x500), 256));
        var code = new List<byte> { 0xBA, 0xEF, 0xBE }; // DX=BEEF must survive the word returns.
        setup.EmitCall(code, "LocalInit", DllData, 0, 1024);
        setup.EmitCall(code, "LocalInit", Data, 0, 256);
        setup.EmitCall(code, "LockSegment", 0xFFFF);      // Data: 1 -> 2
        setup.EmitCall(code, "UnlockSegment", DllData);   // DllData: 1 -> 0
        setup.EmitCall(code, "UnlockSegment", 0xFFFF);    // Data: 2 -> 1
        setup.EmitCall(code, "LockSegment", DllData);     // DllData: 0 -> 1
        setup.EmitCall(code, "UnlockSegment", 0xFFFF);    // Data: 1 -> 0
        setup.Run(code);

        var calls = setup.Calls.Skip(2).ToArray();
        CollectionAssert.AreEqual(new ushort?[] { 23, 24, 24, 23, 24 },
            calls.Select(c => c.Binding.Import.Ordinal).ToArray());
        CollectionAssert.AreEqual(new ushort[] { Data, 0, 1, DllData, 0 }, calls.Select(c => c.After.Ax).ToArray());
        foreach (var call in calls)
        {
            Assert.AreEqual("KERNEL", call.Binding.Import.Module);
            Assert.AreEqual(2, call.Binding.ArgumentBytes);
            Assert.AreEqual((ushort)0xBEEF, call.After.Dx);
        }
        AssertFamilyReturns(setup);
        Assert.AreEqual((byte)1, state.SegmentLockCount(DllData));
        Assert.AreEqual((byte)0, state.SegmentLockCount(Data));
        Assert.AreEqual(0, state.Blocks.OutstandingLocks);
    }

    [TestMethod]
    public void UnlockSegmentRejectsWrongDsWithoutReleasingTheRootLock()
    {
        using var setup = new Probe();
        Assert.IsTrue(setup.Services.LocalInit(DllData, 0, 1024));
        var code = new List<byte>();
        setup.EmitCall(code, "LockSegment", 0xFFFF); // DS has no initialized heap.
        setup.EmitCall(code, "UnlockSegment", 0xFFFF);
        var error = Assert.Throws<InvalidOperationException>(() => setup.Run(code));
        StringAssert.Contains(error.Message, "KERNEL!UnlockSegment (#24)");
        StringAssert.Contains(error.Message, $"got {Data:X4}");
        Assert.AreEqual(0u, setup.Calls.Single().Returned);
        Assert.AreEqual((byte)1, setup.Services.State.SegmentLockCount(DllData));
    }
}
