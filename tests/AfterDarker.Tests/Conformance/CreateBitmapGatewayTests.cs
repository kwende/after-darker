using AfterDarker.Core.Ne;
using AfterDarker.Core.Win16;

namespace AfterDarker.Tests.Conformance;

public sealed partial class Win16ImportGatewayTests
{
    [TestMethod]
    public void CreateBitmapAcceptsPaddedByteArgumentsAndOwnsAnUnselectedMask()
    {
        using var setup = new Probe(drawing: true);
        var drawing = setup.Services.State.Drawing!;
        var code = new List<byte> { 0xBA, 0xEF, 0xBE }; // DX must survive the WORD return.
        // The Win16 SDK declares BYTE planes and depth. PUSH AX need not clear AH.
        setup.EmitCall(code, "CreateBitmap", 17, 3, 0xA501, 0x5A01, 0, 0);
        var end = setup.Run(code);
        var call = setup.Calls.Single();
        Assert.AreEqual(new NeImport("GDI", 48, null), call.Binding.Import);
        Assert.AreEqual(Win16CallingConvention.Pascal, call.Binding.CallingConvention);
        Assert.AreEqual(12, call.Binding.ArgumentBytes);
        Assert.AreEqual((ushort)0xBEEF, end.Dx);
        Assert.AreEqual(call.Before.Sp + 16, (int)end.Sp);
        AssertFamilyReturns(setup);

        ushort handle = end.Ax;
        Assert.AreNotEqual((ushort)0, handle);
        Assert.AreNotEqual(Win16Drawing.DefaultBitmapHandle, handle);
        Assert.AreEqual(17 * 3 * 3, drawing.BitmapBytes);
        CollectionAssert.AreEqual(new byte[17 * 3 * 3], drawing.CopyBitmapPixels(handle));
        Assert.AreEqual((ushort)14, setup.Services.GetObject(handle, 14, new(Data, 0x300)));
        // A 17-bit row rounds up to two WORDs. The host's three-byte RGB storage stays private.
        CollectionAssert.AreEqual(new byte[] { 0, 0, 17, 0, 3, 0, 4, 0, 1, 1, 0, 0, 0, 0 },
            setup.Guest.Read(new(Data, 0x300), 14));
        ushort memory = drawing.CreateCompatibleDC(0x103);
        Assert.AreEqual(Win16Drawing.DefaultBitmapHandle, drawing.SelectObject(memory, handle));
        Assert.IsFalse(drawing.DeleteObject(handle));
        Assert.IsTrue(drawing.DeleteDC(memory));
        Assert.IsTrue(drawing.DeleteObject(handle));
        Assert.AreEqual(0, drawing.BitmapBytes);
    }

    [TestMethod]
    public void CreateBitmapChecksSignedDimensionsAndUsesTheStockBitmapForZeroSize()
    {
        using var setup = new Probe(drawing: true);
        var code = new List<byte>();
        setup.EmitCall(code, "CreateBitmap", 0xFFFF, 7, 1, 1, 0, 0);
        setup.EmitCall(code, "CreateBitmap", 4, 0x8000, 1, 1, 0, 0);
        setup.EmitCall(code, "CreateBitmap", 2049, 1, 1, 1, 0, 0);
        setup.EmitCall(code, "CreateBitmap", 1, 2049, 1, 1, 0, 0);
        setup.EmitCall(code, "CreateBitmap", 0, 12, 1, 1, 0, 0);
        setup.EmitCall(code, "CreateBitmap", 12, 0, 1, 1, 0, 0);
        setup.Run(code);
        CollectionAssert.AreEqual(new ushort[] { 0, 0, 0, 0, Win16Drawing.DefaultBitmapHandle, Win16Drawing.DefaultBitmapHandle },
            setup.Calls.Select(c => c.After.Ax).ToArray());
        AssertFamilyReturns(setup);
        Assert.AreEqual(0, setup.Services.State.Drawing!.LiveBitmapCount);
    }

    [TestMethod]
    [DataRow(2, 1, 0, 0, "got 2 and 1")]
    [DataRow(1, 4, 0, 0, "got 1 and 4")]
    [DataRow(1, 1, 0x1234, 0x5678, "1234:5678")]
    [DataRow(1, 1, 0, 0xFFFF, "0000:FFFF")]
    [DataRow(1, 1, 0x1234, 0, "1234:0000")]
    public void CreateBitmapRejectsUnsupportedInputBeforeAllocating(int planes, int depth, int selector, int offset, string detail)
    {
        using var setup = new Probe(drawing: true);
        var code = new List<byte>();
        setup.EmitCall(code, "CreateBitmap", 64, 64, (ushort)planes, (ushort)depth, (ushort)selector, (ushort)offset);
        var error = Assert.Throws<InvalidOperationException>(() => setup.Run(code));
        StringAssert.Contains(error.Message, "GDI!CreateBitmap (#48)");
        StringAssert.Contains(error.Message, detail);
        Assert.AreEqual(0, setup.Services.State.Drawing!.LiveBitmapCount);
    }
}
