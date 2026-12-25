using AfterDarker.Core.Ne;
using AfterDarker.Core.Win16;

namespace AfterDarker.Tests.Conformance;

public sealed partial class Win16ImportGatewayTests
{
    [TestMethod]
    [DataRow(0x0040)] // Fixed.
    [DataRow(0x0042)] // Movable, like Aquatic Realm.
    public void GuestCanAdvanceFromOffsetFFFFToTheNextSelector(int flags)
    {
        using var setup = new Probe();
        var code = new List<byte>();
        setup.EmitCall(code, "GlobalAlloc", (ushort)flags, 1, 1); // 65,537 bytes
        code.Add(0x50); // PUSH AX
        setup.EmitCall(code, "GlobalLock");
        code.AddRange([
            0x8E, 0xC2,                         // MOV ES,DX
            0x26, 0xC6, 0x06, 0xFF, 0xFF, 0x5A, // MOV byte ptr ES:[FFFF],5A
            0x83, 0xC2, 0x08,                   // ADD DX,8
            0x8E, 0xC2,                         // MOV ES,DX
            0x26, 0xA0, 0, 0,                   // MOV AL,ES:[0]
            0xA2, 0x20, 0,                      // Save the initial byte for the host.
            0x26, 0xC6, 0x06, 0, 0, 0xAB,       // MOV byte ptr ES:[0],AB
            0x06                                // PUSH ES (the second selector)
        ]);
        setup.EmitCall(code, "GlobalHandle");
        var end = setup.Run(code);
        var api = setup.Services;
        ushort handle = setup.Calls[0].After.Ax;
        ushort first = setup.Calls[1].After.Dx;
        ushort last = (ushort)(first + 8);
        Assert.AreNotEqual((ushort)0, handle);
        Assert.AreEqual((flags & 2) != 0, first != handle);
        Assert.AreEqual((first, (ushort)0), (setup.Calls[1].After.Cx, setup.Calls[1].After.Ax));
        Assert.AreEqual((last, handle), (end.Dx, end.Ax));
        AssertFamilyReturns(setup);
        Assert.AreEqual((byte)0, setup.Guest.Read(new(Data, 0x20), 1)[0]);
        Assert.AreEqual((byte)0x5A, setup.Guest.Read(new(first, 65535), 1)[0]);
        Assert.AreEqual((byte)0xAB, setup.Guest.Read(new(last, 0), 1)[0]);
        Assert.Throws<InvalidOperationException>(() => setup.Guest.Read(new(first, 65535), 2));
        Assert.Throws<InvalidOperationException>(() => setup.Guest.Read(new(last, 1), 1));
        Assert.AreEqual(last, api.GlobalFree(last)); // An interior selector is never an independent handle.
        Assert.AreEqual((ushort)0, api.GlobalFree(handle));
        Assert.AreEqual(0u, api.GlobalHandle(last));
        Assert.Throws<InvalidOperationException>(() => setup.Guest.Read(new(first, 0), 1));
        Assert.Throws<InvalidOperationException>(() => setup.Guest.Read(new(last, 0), 1));
    }

    [TestMethod]
    public void OneHandleAccountsForAndRetiresAllSeventeenAquaticRealmSegments()
    {
        using var setup = new Probe();
        setup.Run([0x90]);
        var api = setup.Services;
        const int size = 1_053_624;
        ushort handle = api.GlobalAlloc(GlobalMemoryFlags.Movable | GlobalMemoryFlags.ZeroInit, size);
        var address = api.GlobalLock(handle);
        Assert.AreEqual((ushort)0, address.Offset);
        Assert.AreNotEqual(address.Selector, handle);
        Assert.AreEqual(address, api.GlobalWire(handle));
        Assert.AreEqual(handle, api.GlobalFree(handle));
        Assert.AreEqual(new GlobalHeapSnapshot(1, 0, 1, 1, size, size, 1), api.State.Blocks.HeapSnapshot());

        FarPointer16 LastByte(int slot) => new((ushort)(address.Selector + 8 * slot),
            slot == 16 ? (ushort)5047 : ushort.MaxValue);
        for (int slot = 0; slot < 17; slot++)
        {
            var end = LastByte(slot);
            Assert.AreEqual(((uint)end.Selector << 16) | handle, api.GlobalHandle(end.Selector));
            setup.Guest.Write(end, [(byte)(slot + 1)]);
        }
        for (int slot = 0; slot < 17; slot++)
            Assert.AreEqual((byte)(slot + 1), setup.Guest.Read(LastByte(slot), 1)[0]);
        Assert.Throws<InvalidOperationException>(() => setup.Guest.Write(new(LastByte(16).Selector, 5048), [1]));
        Assert.IsTrue(api.GlobalUnWire(handle));
        Assert.AreEqual((ushort)0, api.GlobalFree(handle));
        Assert.AreEqual(new GlobalHeapSnapshot(1, 1, 0, 1, 0, size, 0), api.State.Blocks.HeapSnapshot());
        for (int slot = 0; slot < 17; slot++)
        {
            Assert.AreEqual(0u, api.GlobalHandle(LastByte(slot).Selector));
            Assert.Throws<InvalidOperationException>(() => setup.Guest.Read(LastByte(slot), 1));
        }
        ushort next = api.GlobalAlloc(GlobalMemoryFlags.Fixed, size);
        Assert.AreEqual(address.Selector, next);
        for (int slot = 0; slot < 17; slot++)
            Assert.AreEqual((byte)0, setup.Guest.Read(LastByte(slot), 1)[0]);
        Assert.AreEqual((ushort)0, api.GlobalFree(next));
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void GuestCannotUsePagePaddingAfterTheLastSegment(bool write)
    {
        using var setup = new Probe();
        var code = new List<byte>();
        setup.EmitCall(code, "GlobalAlloc", 0x40, 1, 1);
        code.AddRange([0x83, 0xC0, 8, 0x8E, 0xC0]); // ADD AX,8 / MOV ES,AX
        code.AddRange([0x26, write ? (byte)0xA2 : (byte)0xA0, 1, 0]);
        var error = Assert.Throws<InvalidOperationException>(() => setup.Run(code));
        StringAssert.Contains(error.Message, write ? "Invalid heap write" : "Invalid heap read");
        StringAssert.Contains(error.Message, ":0001, length 1");
    }
}
