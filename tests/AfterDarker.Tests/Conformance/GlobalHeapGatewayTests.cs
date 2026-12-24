using AfterDarker.Core.Win16;

namespace AfterDarker.Tests.Conformance;

public sealed partial class Win16ImportGatewayTests
{
    [TestMethod]
    [DataRow(false, false)]
    [DataRow(true, false)]
    [DataRow(false, true)]
    [DataRow(true, true)]
    public void CpuCannotUsePagePaddingAfterAllocationOrShrink(bool write, bool reuse)
    {
        using var setup = new Probe();
        var code = new List<byte>();
        setup.EmitCall(code, "GlobalAlloc", 0x40, 0, reuse ? (ushort)100 : (ushort)60);
        code.AddRange([0x8E, 0xC0]); // MOV ES,AX
        if (reuse)
        {
            code.Add(0x50);
            setup.EmitCall(code, "GlobalFree");
            setup.EmitCall(code, "GlobalAlloc", 0x40, 0, 60);
        }
        // Byte 59 is valid. A word starting there crosses the allocation boundary.
        code.AddRange([0x26, 0xA0, 59, 0, 0x26, write ? (byte)0xA3 : (byte)0xA1, 59, 0]);
        var error = Assert.Throws<InvalidOperationException>(() => setup.Run(code));
        StringAssert.Contains(error.Message, write ? "Invalid heap write" : "Invalid heap read");
        StringAssert.Contains(error.Message, ":003B, length 2");
    }

    [TestMethod]
    public void FixedHandleIsTheSelectorAndRecycledStorageIsZeroed()
    {
        using var setup = new Probe();
        var code = new List<byte>();
        setup.EmitCall(code, "GetVersion");
        setup.EmitCall(code, "GlobalAlloc", 0x60, 0, 60);
        code.AddRange([0x8B, 0xF0, 0x56]); // MOV SI,AX / PUSH SI
        setup.EmitCall(code, "GlobalLock");
        code.AddRange([0x8E, 0xC2, 0x26, 0xC6, 0x06, 59, 0, 0xAA]); // ES=DX, dirty byte 59.
        code.Add(0x56);
        setup.EmitCall(code, "GlobalUnWire"); // no wire was taken by GlobalLock
        code.Add(0x56);
        setup.EmitCall(code, "GlobalFree");
        setup.EmitCall(code, "GlobalAlloc", 0x40, 1, 0); // DWORD 65536
        // ES still holds the recycled selector. Read byte 59, then write the last byte of the larger block.
        code.AddRange([0x26, 0x8A, 0x1E, 59, 0, 0x26, 0xC6, 0x06, 0xFF, 0xFF, 0x42]);
        var final = setup.Run(code);
        var calls = setup.Calls;
        Assert.AreEqual((ushort)0x0A03, calls[0].After.Ax);
        Assert.AreEqual((ushort)0, calls[0].After.Dx);
        ushort handle = calls[1].After.Ax;
        Assert.AreNotEqual((ushort)0, handle);
        Assert.AreEqual(handle, calls[2].After.Dx);
        Assert.AreEqual(handle, calls[2].After.Cx);
        Assert.AreEqual((ushort)0, calls[2].After.Ax);
        Assert.AreEqual(0u, calls[3].Returned);
        Assert.AreEqual(0u, calls[4].Returned);
        Assert.AreEqual(handle, calls[5].After.Ax);
        Assert.AreEqual(0, final.Bx & 0xFF);
        Assert.AreEqual((byte)0x42, setup.Guest.Read(new(handle, 65535), 1)[0]);
        Assert.AreEqual(new GlobalHeapSnapshot(2, 1, 1, 1, 65536, 65536, 0), setup.Services.State.Blocks.HeapSnapshot());
        AssertFamilyReturns(setup);
        Assert.AreEqual((ushort)0, setup.Services.GlobalFree(handle));
        Assert.Throws<InvalidOperationException>(() => setup.Services.GlobalLock(handle));
        Assert.Throws<InvalidOperationException>(() => setup.Guest.Read(new(handle, 0), 1));
        Assert.AreEqual(handle, setup.Services.GlobalFree(handle));
    }

    [TestMethod]
    public void WiresProtectGuestBlocksAndCannotRetireHostRecords()
    {
        using var setup = new Probe();
        var code = new List<byte>();
        setup.EmitCall(code, "GlobalAlloc", 0, 0, 0x8001);
        code.AddRange([0x8B, 0xF0]); // save handle in SI
        foreach (string name in new[] { "GlobalWire", "GlobalWire", "GlobalUnlock", "GlobalFree",
            "GlobalUnWire", "GlobalUnWire", "GlobalFree" })
        {
            code.Add(0x56);
            setup.EmitCall(code, name);
        }
        setup.EmitCall(code, "GlobalLock", 0x102);
        setup.EmitCall(code, "GlobalUnWire", 0x102);
        setup.EmitCall(code, "GlobalFree", 0x102);
        setup.EmitCall(code, "GlobalUnlock", 0x102);
        setup.Run(code);
        var c = setup.Calls;
        ushort h = c[0].After.Ax;
        Assert.AreNotEqual((ushort)0, h);
        Assert.AreEqual(h, c[1].After.Dx);
        Assert.AreEqual((ushort)0, c[1].After.Ax);
        Assert.AreEqual((uint)h << 16, c[2].Returned);
        Assert.AreEqual(h, c[4].After.Ax);
        Assert.AreEqual((ushort)0, c[5].After.Ax);
        Assert.AreEqual((ushort)1, c[6].After.Ax);
        Assert.AreEqual((ushort)0, c[7].After.Ax);
        Assert.AreEqual(0u, c[9].Returned);
        Assert.AreEqual(0x102u, c[10].Returned);
        Assert.AreEqual(0, setup.Services.State.Blocks.OutstandingLocks);
        Assert.AreEqual(new GlobalHeapSnapshot(1, 1, 0, 1, 0, 0x8001, 0), setup.Services.State.Blocks.HeapSnapshot());
        AssertFamilyReturns(setup);
    }

    [TestMethod]
    public void RejectedLengthsDoNotWrapOrConsumeSelectors()
    {
        using var setup = new Probe();
        var code = new List<byte>();
        setup.EmitCall(code, "GlobalAlloc", 0x40, 0, 0);
        setup.EmitCall(code, "GlobalAlloc", 0x40, 1, 1);
        setup.EmitCall(code, "GlobalAlloc", 0x40, 0xFFFF, 0xFFFF);
        setup.Run(code);
        Assert.IsTrue(setup.Calls.All(c => c.After.Ax == 0));
        Assert.AreEqual(default(GlobalHeapSnapshot), setup.Services.State.Blocks.HeapSnapshot());
        AssertFamilyReturns(setup);
    }

    [TestMethod]
    public void MovableRequestsStopAtTheGatewayWithoutPublishingAFixedBlock()
    {
        using var setup = new Probe();
        var code = new List<byte>();
        setup.EmitCall(code, "GlobalAlloc", 0x42, 0, 20);
        var error = Assert.Throws<InvalidOperationException>(() => setup.Run(code));
        StringAssert.Contains(error.Message, "GlobalAlloc flags 0x0042");
        Assert.AreEqual(default(GlobalHeapSnapshot), setup.Services.State.Blocks.HeapSnapshot());
    }
}
