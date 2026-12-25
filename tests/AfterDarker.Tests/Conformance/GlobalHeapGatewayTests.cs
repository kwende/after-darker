using AfterDarker.Core.Win16;

namespace AfterDarker.Tests.Conformance;

public sealed partial class Win16ImportGatewayTests
{
    [TestMethod]
    public void SharedBlocksBelongToCallingCodeEvenWithAnUnrelatedDataSelector()
    {
        using var setup = new Probe();
        var code = new List<byte>();
        setup.EmitCall(code, "GlobalAlloc", 0x2042, 0, 81);
        setup.EmitCall(code, "GlobalAlloc", 0x0002, 0, 20);
        setup.Run(code);
        var api = setup.Services;
        var heap = api.State.Blocks;
        ushort shared = setup.Calls[0].After.Ax;
        var sharedAddress = api.GlobalLock(shared);
        ushort ordinary = setup.Calls[1].After.Ax;
        ushort otherImage = api.GlobalAlloc(GlobalMemoryFlags.Share, 12, DllData);
        heap.ReleaseModuleBlocks([Data, Gateway]);
        Assert.AreEqual(3, heap.HeapSnapshot().LiveBlocks);
        heap.ReleaseModuleBlocks([Code]);
        Assert.Throws<InvalidOperationException>(() => setup.Guest.Read(sharedAddress, 1));
        Assert.AreEqual(2, heap.HeapSnapshot().LiveBlocks);
        Assert.AreEqual(1L, heap.HeapSnapshot().ModuleReleases);
        Assert.AreEqual(81L, heap.HeapSnapshot().ModuleBytesReleased);
        Assert.AreEqual((ushort)0, api.GlobalFree(otherImage));
        heap.ReleaseModuleBlocks([DllData, Code]); // Explicitly released or already unloaded.
        Assert.AreEqual(1, heap.HeapSnapshot().LiveBlocks);
        Assert.AreEqual(20, heap.HeapSnapshot().LiveBytes);
        Assert.AreEqual((ushort)0, api.GlobalFree(ordinary));
        Assert.AreEqual(3L, heap.HeapSnapshot().Frees);
        Assert.AreEqual(1L, heap.HeapSnapshot().ModuleReleases);
    }

    [TestMethod]
    public void UnloadRespectsWiresAndRecycledHandlesDoNotInheritOwnership()
    {
        using var setup = new Probe();
        setup.Run([0x90]);
        var api = setup.Services;
        var heap = api.State.Blocks;
        ushort owned = api.GlobalAlloc(GlobalMemoryFlags.Share, 65537, Code);
        var address = api.GlobalWire(owned);
        Assert.Throws<InvalidOperationException>(() => heap.ReleaseModuleBlocks([Code]));
        Assert.AreEqual(0L, heap.HeapSnapshot().Frees);
        Assert.IsTrue(api.GlobalUnWire(owned));
        heap.ReleaseModuleBlocks([Code]);
        Assert.AreEqual(0u, api.GlobalHandle((ushort)(address.Selector + 8)));
        ushort reused = api.GlobalAlloc(GlobalMemoryFlags.Fixed, 1, Code);
        Assert.AreEqual(owned, reused);
        heap.ReleaseModuleBlocks([Code]);
        Assert.AreEqual(1, heap.HeapSnapshot().LiveBlocks);
        Assert.AreEqual((ushort)0, api.GlobalFree(reused));
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void CachedPageRejectsCpuAccessThroughAReleasedSelector(bool write)
    {
        using var setup = new Probe(reuseSmallBlockPages: true);
        var code = new List<byte>();
        setup.EmitCall(code, "GlobalAlloc", 0x40, 0, 60);
        code.AddRange([0x8E, 0xC0, 0x50]); // MOV ES,AX then PUSH AX for GlobalFree.
        setup.EmitCall(code, "GlobalFree");
        code.AddRange([0x26, write ? (byte)0xA3 : (byte)0xA1, 0, 0]);
        var error = Assert.Throws<InvalidOperationException>(() => setup.Run(code));
        StringAssert.Contains(error.Message, write ? "Invalid heap write" : "Invalid heap read");
        Assert.AreEqual(1, setup.Guest.IdlePageCount);
    }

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
        setup.EmitCall(code, "GlobalAlloc", 0x40, 0x0100, 1); // 16 MiB + 1.
        setup.EmitCall(code, "GlobalAlloc", 0x40, 0x7FFF, 0xFFFF);
        setup.EmitCall(code, "GlobalAlloc", 0x40, 0xFFFF, 0xFFFF);
        setup.Run(code);
        Assert.IsTrue(setup.Calls.All(c => c.After.Ax == 0));
        Assert.AreEqual(default(GlobalHeapSnapshot), setup.Services.State.Blocks.HeapSnapshot());
        AssertFamilyReturns(setup);
    }

    [TestMethod]
    [DataRow(0x2042, 81)]
    [DataRow(0x0042, 20)]
    [DataRow(0x0002, 35000)]
    [DataRow(0x0060, 60)]
    public void GlobalHandleRecoversTheLiveHeapHandleThroughThePascalGateway(int flags, int bytes)
    {
        using var setup = new Probe();
        var code = new List<byte>();
        setup.EmitCall(code, "GlobalAlloc", (ushort)flags, 0, (ushort)bytes);
        code.Add(0x50); // PUSH AX
        setup.EmitCall(code, "GlobalLock");
        code.AddRange([0x8E, 0xC2, 0x06, 0xBA, 0xEF, 0xBE]); // MOV ES,DX / PUSH ES / poison DX
        setup.EmitCall(code, "GlobalHandle");
        code.AddRange([0x50, 0x50]); // Keep one copy of the recovered handle for GlobalFree.
        setup.EmitCall(code, "GlobalUnlock");
        setup.EmitCall(code, "GlobalFree");
        code.Add(0x06); // PUSH ES, saved selector now retired
        setup.EmitCall(code, "GlobalHandle");
        setup.Run(code);
        var calls = setup.Calls;
        ushort handle = calls[0].After.Ax;
        ushort selector = calls[1].After.Dx;
        Assert.AreNotEqual((ushort)0, handle);
        Assert.AreNotEqual((ushort)0, selector);
        Assert.AreEqual((flags & 2) != 0, handle != selector);
        Assert.AreEqual((uint)selector << 16, calls[1].Returned);
        Assert.AreEqual(selector, calls[1].After.Cx);
        Assert.AreEqual((ushort)21, calls[2].Binding.Import.Ordinal);
        Assert.AreEqual(selector, calls[2].Arguments.Single());
        Assert.AreEqual((ushort)0xBEEF, calls[2].Before.Dx);
        Assert.AreEqual((selector, handle), (calls[2].After.Dx, calls[2].After.Ax));
        Assert.AreEqual(handle, calls[3].Arguments.Single());
        Assert.AreEqual(handle, calls[4].Arguments.Single());
        Assert.AreEqual(0u, calls[3].Returned);
        Assert.AreEqual(0u, calls[4].Returned);
        Assert.AreEqual((0, 0), ((int)calls[5].After.Dx, (int)calls[5].After.Ax));
        Assert.AreEqual(new GlobalHeapSnapshot(1, 1, 0, 1, 0, bytes, 0), setup.Services.State.Blocks.HeapSnapshot());
        AssertFamilyReturns(setup);
    }

    [TestMethod]
    public void MovableGlobalLocksAreUncountedWhileExplicitWiresProtectTheBlock()
    {
        using var setup = new Probe();
        setup.Run([0x90]); // Install the probe's GDT.
        var api = setup.Services;
        ushort handle = api.GlobalAlloc(GlobalMemoryFlags.Movable | GlobalMemoryFlags.Share, 81);
        var pointer = api.GlobalLock(handle);
        Assert.AreEqual(pointer, api.GlobalLock(handle));
        Assert.AreEqual(0, api.State.Blocks.OutstandingLocks);
        Assert.AreEqual(0u, api.GlobalHandle(handle)); // A movable handle is not a selector.
        Assert.AreEqual(0u, api.GlobalHandle(Data)); // Resident records share this selector.
        Assert.AreEqual(pointer.Selector, api.GlobalFree(pointer.Selector));
        Assert.Throws<InvalidOperationException>(() => api.GlobalLock(pointer.Selector));
        Assert.Throws<InvalidOperationException>(() => setup.Guest.Read(new(handle, 0), 1));
        setup.Guest.Write(new(pointer.Selector, 80), [0x5A]);
        Assert.AreEqual(pointer, api.GlobalWire(handle));
        Assert.AreEqual((ushort)0, api.GlobalUnlock(handle));
        Assert.AreEqual((ushort)0, api.GlobalUnlock(handle));
        Assert.AreEqual(1, api.State.Blocks.OutstandingLocks);
        Assert.AreEqual(0, api.State.Blocks.ResidentLocks);
        Assert.AreEqual(handle, api.GlobalFree(handle));
        Assert.IsTrue(api.GlobalUnWire(handle));
        Assert.AreEqual((ushort)0, api.GlobalFree(handle));
        Assert.AreEqual(0u, api.GlobalHandle(pointer.Selector));

        ushort recycled = api.GlobalAlloc(GlobalMemoryFlags.Fixed, 81);
        Assert.AreEqual(pointer.Selector, recycled);
        Assert.AreEqual(((uint)recycled << 16) | recycled, api.GlobalHandle(recycled));
        Assert.Throws<InvalidOperationException>(() => api.GlobalLock(handle));
        Assert.AreEqual(handle, api.GlobalFree(handle));
        CollectionAssert.AreEqual(new byte[81], setup.Guest.Read(pointer, 81));
        Assert.AreEqual((ushort)0, api.GlobalFree(recycled));
    }

    [TestMethod]
    public void DiscardableRequestsStopAtTheGatewayWithoutPublishingABlock()
    {
        using var setup = new Probe();
        var code = new List<byte>();
        setup.EmitCall(code, "GlobalAlloc", 0x1042, 0, 20);
        var error = Assert.Throws<InvalidOperationException>(() => setup.Run(code));
        StringAssert.Contains(error.Message, "GlobalAlloc flags 0x1042");
        Assert.AreEqual(default(GlobalHeapSnapshot), setup.Services.State.Blocks.HeapSnapshot());
    }
}
