using AfterDarker.Core.Win16;

namespace AfterDarker.Tests.Conformance;

public sealed partial class Win16ImportGatewayTests
{
    [TestMethod]
    public void SystemLibraryQueriesBorrowDistinctResidentGuestBlocks()
    {
        using var setup = new Probe();
        setup.Guest.Write(new(Data, 0x350), "GDI.EXE\0user.exe\0gdi.exe\0"u8.ToArray());
        var code = new List<byte> { 0xBA, 0xEF, 0xBE };
        foreach (ushort name in new ushort[] { 0x350, 0x358, 0x361 })
        {
            setup.EmitCall(code, "LoadLibrary", Data, name);
            code.AddRange([0x50, 0x50]); // PUSH AX twice for GlobalSize and FreeLibrary.
            setup.EmitCall(code, "GlobalSize");
            setup.EmitCall(code, "FreeLibrary");
        }
        setup.Run(code);
        AssertFamilyReturns(setup);
        ushort gdi = setup.Calls[0].After.Ax, user = setup.Calls[3].After.Ax;
        Assert.IsTrue(gdi >= 32 && user >= 32);
        Assert.AreNotEqual(gdi, user);
        Assert.AreEqual(gdi, setup.Calls[6].After.Ax);
        for (int i = 0; i < setup.Calls.Count; i += 3)
        {
            var load = setup.Calls[i];
            var size = setup.Calls[i + 1];
            var release = setup.Calls[i + 2];
            Assert.AreEqual((ushort)20, size.Binding.Import.Ordinal);
            Assert.AreEqual(load.After.Ax, size.Arguments.Single());
            Assert.AreEqual((uint)4096, size.Returned);
            Assert.AreEqual(((ushort)0, (ushort)4096), (size.After.Dx, size.After.Ax));
            Assert.AreEqual((ushort)96, release.Binding.Import.Ordinal);
            Assert.AreEqual(load.After.Ax, release.Arguments.Single());
            Assert.AreEqual((release.Before.Dx, release.Before.Ax), (release.After.Dx, release.After.Ax));
        }
        Assert.AreEqual((ushort)0xBEEF, setup.Calls[0].After.Dx);
        var api = setup.Services;
        Assert.AreEqual((uint)4096, api.GlobalSize(gdi));
        Assert.AreEqual(gdi, api.GlobalFree(gdi)); // The caller never owned the backing block.
        Assert.AreEqual(0, api.State.Blocks.HeapSnapshot().LiveBlocks);
        Assert.Throws<InvalidOperationException>(() => api.FreeLibrary(gdi));
        Assert.AreEqual(gdi, api.LoadLibrary(new(Data, 0x350)));
        Assert.AreEqual(gdi, api.LoadLibrary(new(Data, 0x361)));
        api.FreeLibrary(gdi);
        api.FreeLibrary(gdi);
        Assert.Throws<InvalidOperationException>(() => api.FreeLibrary(gdi));
    }

    [TestMethod]
    public void ZeroFlagGrowthPreservesMovableIdentityContentsAndSharedOwner()
    {
        using var setup = new Probe();
        var code = new List<byte>();
        setup.EmitCall(code, "GlobalAlloc", 0x2042, 0, 16);
        code.AddRange([0x50, 0x50, 0x50]); // Save the handle for resize, unlock and lock.
        setup.EmitCall(code, "GlobalLock");
        code.AddRange([0x8E, 0xC2, 0x26, 0xC6, 0x06, 15, 0, 0x41]); // ES=DX, last old byte.
        setup.EmitCall(code, "GlobalUnlock");
        setup.EmitCall(code, "GlobalReAlloc", 0, 32, 0);
        code.AddRange([0x26, 0xC6, 0x06, 31, 0, 0x42]); // Write through the saved selector.
        var end = setup.Run(code);
        AssertFamilyReturns(setup);

        var api = setup.Services;
        ushort handle = setup.Calls[0].After.Ax;
        var resize = setup.Calls[3];
        CollectionAssert.AreEqual(new ushort[] { handle, 0, 32, 0 }, resize.Arguments.ToArray());
        Assert.AreEqual(handle, end.Ax);
        Assert.AreEqual(resize.Before.Dx, end.Dx);
        var address = api.GlobalLock(handle);
        Assert.AreNotEqual(handle, address.Selector);
        Assert.AreEqual(setup.Calls[1].After.Dx, address.Selector);
        Assert.AreEqual(32u, api.GlobalSize(handle));
        var bytes = setup.Guest.Read(address, 32);
        Assert.AreEqual((byte)0x41, bytes[15]);
        Assert.IsFalse(bytes.AsSpan(16, 15).ContainsAnyExcept((byte)0)); // Host zero-fill policy.
        Assert.AreEqual((byte)0x42, bytes[31]);
        Assert.Throws<InvalidOperationException>(() => setup.Guest.Read(address, 33));
        Assert.AreEqual((ushort)0, api.GlobalReAlloc(handle, 65537, 0));
        Assert.AreEqual(32u, api.GlobalSize(handle));
        CollectionAssert.AreEqual(bytes, setup.Guest.Read(address, 32));

        var heap = api.State.Blocks;
        Assert.AreEqual(32, heap.HeapSnapshot().LiveBytes);
        heap.ReleaseModuleBlocks([Code]);
        Assert.AreEqual(32L, heap.HeapSnapshot().ModuleBytesReleased);
        Assert.AreEqual(0, heap.HeapSnapshot().LiveBlocks);
    }

    [TestMethod]
    public void GlobalSizeReportsWholeBlocksAcrossSelectorsAndAfterGrowth()
    {
        using var setup = new Probe();
        var code = new List<byte>();
        setup.EmitCall(code, "GlobalAlloc", 2, 1, 0x2110); // 74,000 bytes.
        code.AddRange([0x50, 0x50, 0x50]);
        setup.EmitCall(code, "GlobalSize");
        setup.EmitCall(code, "GlobalFree");
        setup.EmitCall(code, "GlobalSize");
        setup.EmitCall(code, "GlobalSize", 2); // File-not-found is not a handle.
        setup.Run(code);
        AssertFamilyReturns(setup);
        var size = setup.Calls[1];
        Assert.AreEqual(74000u, size.Returned);
        Assert.AreEqual(((ushort)1, (ushort)0x2110), (size.After.Dx, size.After.Ax));
        Assert.AreEqual(0u, setup.Calls[3].Returned);
        Assert.AreEqual(0u, setup.Calls[4].Returned);
        var api = setup.Services;
        ushort handle = api.GlobalAlloc(GlobalMemoryFlags.Movable, 103);
        Assert.AreEqual(103u, api.GlobalSize(handle));
        Assert.AreEqual(handle, api.GlobalReAlloc(handle, 12584, GlobalMemoryFlags.Movable | GlobalMemoryFlags.ZeroInit));
        Assert.AreEqual(12584u, api.GlobalSize(handle));
        Assert.AreEqual((ushort)0, api.GlobalFree(handle));
        ushort fixedHandle = api.GlobalAlloc(0, 61);
        Assert.AreEqual(61u, api.GlobalSize(fixedHandle));
        Assert.AreEqual((ushort)0, api.GlobalFree(fixedHandle));
    }
}
