using AfterDarker.Core.Ne;
using AfterDarker.Core.Win16;

namespace AfterDarker.Tests.Conformance;

public sealed partial class Win16ImportGatewayTests
{
    [TestMethod]
    public void BitmapBitsTransferTopDownBgrWithWordPaddingAndPreservePartialPixels()
    {
        using var setup = new Probe(drawing: true);
        var drawing = setup.Services.State.Drawing!;
        byte[] rgb = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18];
        ushort handle = drawing.CreateBitmap(new(3, 2, 24, rgb));
        setup.Guest.Write(new(Data, 0x350), Enumerable.Repeat((byte)0xCC, 21).ToArray());
        setup.Guest.Write(new(Data, 0x380), [30, 20, 10, 60, 50, 40, 90, 80, 70, 0xFF, 120, 110]);
        var code = new List<byte>();
        // High word must participate in clamping. A short Set ends after the blue of row two.
        setup.EmitCall(code, "GetBitmapBits", handle, 1, 0, Data, 0x350);
        setup.EmitCall(code, "SetBitmapBits", handle, 0, 11, Data, 0x380);
        setup.Run(code);
        Assert.AreEqual(new NeImport("GDI", 74, null), setup.Calls[0].Binding.Import);
        Assert.AreEqual(new NeImport("GDI", 106, null), setup.Calls[1].Binding.Import);
        foreach (var call in setup.Calls)
        {
            Assert.AreEqual(Win16CallingConvention.Pascal, call.Binding.CallingConvention);
            Assert.AreEqual(10, call.Binding.ArgumentBytes);
            Assert.AreEqual(Win16ReturnLayout.DwordInDxAx, call.Binding.ReturnLayout);
            Assert.AreEqual((ushort)0, call.After.Dx);
        }
        Assert.AreEqual((ushort)20, setup.Calls[0].After.Ax);
        Assert.AreEqual((ushort)11, setup.Calls[1].After.Ax);
        AssertFamilyReturns(setup);
        CollectionAssert.AreEqual(new byte[] { 3, 2, 1, 6, 5, 4, 9, 8, 7, 0, 12, 11, 10, 15, 14, 13, 18, 17, 16, 0, 0xCC },
            setup.Guest.Read(new(Data, 0x350), 21));
        CollectionAssert.AreEqual(new byte[] { 10, 20, 30, 40, 50, 60, 70, 80, 90, 10, 11, 120, 13, 14, 15, 16, 17, 18 },
            drawing.CopyBitmapPixels(handle));
    }

    [TestMethod]
    public void BitmapBitsPackMaskHighBitFirstAndIgnoreUnusedBitsAndPadding()
    {
        using var setup = new Probe(drawing: true);
        ushort handle = setup.Services.CreateBitmap(17, 2, 1, 1, default);
        setup.Guest.Write(new(Data, 0x350), [0x80, 1, 0xFF, 0xCC, 0x41, 0x80, 0x7F, 0xFF]);
        setup.Guest.Write(new(Data, 0x370), [0xCC, 0xCC, 0xCC]);
        var code = new List<byte>();
        setup.EmitCall(code, "SetBitmapBits", handle, 0xFFFF, 0xFFFF, Data, 0x350);
        setup.EmitCall(code, "GetBitmapBits", handle, 0, 8, Data, 0x360);
        setup.EmitCall(code, "GetBitmapBits", handle, 0, 1, Data, 0x370);
        setup.Run(code);
        CollectionAssert.AreEqual(new ushort[] { 8, 8, 1 }, setup.Calls.Select(c => c.After.Ax).ToArray());
        AssertFamilyReturns(setup);
        CollectionAssert.AreEqual(new byte[] { 0x80, 1, 0x80, 0, 0x41, 0x80, 0, 0 }, setup.Guest.Read(new(Data, 0x360), 8));
        CollectionAssert.AreEqual(new byte[] { 0x80, 0xCC, 0xCC }, setup.Guest.Read(new(Data, 0x370), 3));
        var expected = new byte[17 * 2 * 3];
        foreach (int pixel in new[] { 0, 15, 16, 17 + 1, 17 + 7, 17 + 8 })
            expected.AsSpan(pixel * 3, 3).Fill(255);
        CollectionAssert.AreEqual(expected, setup.Services.State.Drawing!.CopyBitmapPixels(handle));
    }

    [TestMethod]
    public void BitmapBitsCanFillOneWholeSelectorAndReturnTheHighWord()
    {
        using var setup = new Probe(drawing: true);
        const ushort buffer = 0x50;
        var bits = new byte[65536];
        bits[^1] = 1;
        setup.Guest.Map(buffer, 0xA0000, bits, false);
        ushort handle = setup.Services.CreateBitmap(1024, 512, 1, 1, default);
        var code = new List<byte>();
        setup.EmitCall(code, "GetBitmapBits", handle, 0, 0, 0, 0);
        setup.EmitCall(code, "SetBitmapBits", handle, 1, 0, buffer, 0);
        setup.EmitCall(code, "GetBitmapBits", handle, 1, 0, buffer, 0);
        setup.Run(code);
        foreach (var call in setup.Calls) Assert.AreEqual(((ushort)1, (ushort)0), (call.After.Dx, call.After.Ax));
        AssertFamilyReturns(setup);
        Assert.AreEqual((byte)255, setup.Services.State.Drawing!.CopyBitmapPixels(handle)[^1]);
        CollectionAssert.AreEqual(bits, setup.Guest.Read(new(buffer, 0), bits.Length));
    }

    [TestMethod]
    public void BitmapBitsRejectInvalidHandlesAndEmptyTransfersWithoutTouchingMemory()
    {
        using var setup = new Probe(drawing: true);
        ushort handle = setup.Services.CreateBitmap(9, 2, 1, 1, default);
        var code = new List<byte>();
        foreach (string name in new[] { "GetBitmapBits", "SetBitmapBits" })
        {
            setup.EmitCall(code, name, 0xFFFF, 0, 4, 0xFFFF, 1);
            setup.EmitCall(code, name, Win16Drawing.DefaultBitmapHandle, 0, 4, 0xFFFF, 1);
            setup.EmitCall(code, name, handle, 0, 0, 0xFFFF, 1);
        }
        setup.EmitCall(code, "GetBitmapBits", handle, 0xFFFF, 0xFFFF, 0xFFFF, 1);
        setup.EmitCall(code, "SetBitmapBits", handle, 0, 4, 0, 0);
        setup.Run(code);
        foreach (var call in setup.Calls) Assert.AreEqual(0u, call.Returned);
        AssertFamilyReturns(setup);
    }

    [TestMethod]
    [DataRow("GetBitmapBits", 4094)]
    [DataRow("SetBitmapBits", 4094)]
    [DataRow("GetBitmapBits", 65534)]
    [DataRow("SetBitmapBits", 65534)]
    public void BitmapBitsFailBeforePartialTransferAtDescriptorOrOffsetBoundary(string name, int offset)
    {
        using var setup = new Probe(drawing: true);
        ushort handle = setup.Services.CreateBitmap(9, 2, 1, 1, default);
        setup.Guest.Write(new(Data, 4094), [0xFF, 0xFF]);
        var code = new List<byte>();
        setup.EmitCall(code, name, handle, 0, 4, Data, (ushort)offset);
        var error = Assert.Throws<InvalidOperationException>(() => setup.Run(code));
        StringAssert.Contains(error.Message, "GDI!" + name);
        CollectionAssert.AreEqual(new byte[] { 0xFF, 0xFF }, setup.Guest.Read(new(Data, 4094), 2));
        CollectionAssert.AreEqual(new byte[54], setup.Services.State.Drawing!.CopyBitmapPixels(handle));
    }
}
