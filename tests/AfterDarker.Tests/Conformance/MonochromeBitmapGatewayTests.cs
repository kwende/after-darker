using AfterDarker.Core.Ne;
using AfterDarker.Core.Rendering;
using AfterDarker.Core.Win16;
using AfterDarker.Tests.Fixtures;
using static AfterDarker.Tests.Conformance.WindowsDrawingOracle;

namespace AfterDarker.Tests.Conformance;

public sealed partial class Win16ImportGatewayTests
{
    [TestMethod]
    public void CompatibleBitmapTracksTheSelectedFormatAcrossStockColorAndMaskSelections()
    {
        using var setup = new Probe(drawing: true);
        var drawing = setup.Services.State.Drawing!;
        ushort dc = drawing.CreateCompatibleDC(0x103);
        ushort color = drawing.CreateCompatibleBitmap(0x103, 3, 2);
        var code = new List<byte> { 0xBA, 0xEF, 0xBE };
        setup.EmitCall(code, "CreateCompatibleBitmap", dc, 17, 3);
        setup.EmitCall(code, "SelectObject", dc, color);
        setup.EmitCall(code, "CreateCompatibleBitmap", dc, 17, 3);
        setup.EmitCall(code, "SelectObject", dc, 0x501);
        setup.EmitCall(code, "CreateCompatibleBitmap", dc, 17, 3);
        setup.EmitCall(code, "SelectObject", dc, Win16Drawing.DefaultBitmapHandle);
        setup.EmitCall(code, "DeleteObject", 0x501);
        setup.EmitCall(code, "CreateCompatibleBitmap", dc, 17, 3);
        setup.EmitCall(code, "CreateCompatibleBitmap", dc, 0, 3);
        setup.EmitCall(code, "GetObject", Win16Drawing.DefaultBitmapHandle, 14, Data, 0x300);
        setup.EmitCall(code, "GetObject", 0x501, 14, Data, 0x310);
        setup.EmitCall(code, "GetObject", 0x502, 14, Data, 0x320);
        setup.EmitCall(code, "GetObject", 0x503, 14, Data, 0x330);
        setup.Run(code);
        AssertFamilyReturns(setup);
        foreach (var call in setup.Calls.Where(c => c.Binding.Implementation == Win16Imports.Handler.CreateCompatibleBitmap))
        {
            Assert.AreEqual(new NeImport("GDI", 51, null), call.Binding.Import);
            Assert.AreEqual(call.Before.Sp + 10, (int)call.After.Sp);
            Assert.AreEqual((ushort)0xBEEF, call.After.Dx);
        }
        CollectionAssert.AreEqual(new ushort[] { 0x501, Win16Drawing.DefaultBitmapHandle, 0x502, color,
            0x503, 0x501, 1, 0x501, Win16Drawing.DefaultBitmapHandle, 14, 14, 14, 14 },
            setup.Calls.Select(c => c.After.Ax).ToArray());
        // BITMAP16 scanlines are word-aligned even though the source DIB rows are DWORD-aligned.
        byte[] mask = [0, 0, 17, 0, 3, 0, 4, 0, 1, 1, 0, 0, 0, 0];
        CollectionAssert.AreEqual(new byte[] { 0, 0, 1, 0, 1, 0, 2, 0, 1, 1, 0, 0, 0, 0 }, setup.Guest.Read(new(Data, 0x300), 14));
        CollectionAssert.AreEqual(mask, setup.Guest.Read(new(Data, 0x310), 14));
        CollectionAssert.AreEqual(new byte[] { 0, 0, 17, 0, 3, 0, 52, 0, 1, 24, 0, 0, 0, 0 }, setup.Guest.Read(new(Data, 0x320), 14));
        CollectionAssert.AreEqual(mask, setup.Guest.Read(new(Data, 0x330), 14));
        Assert.AreEqual(4, drawing.LiveBitmapCount);
        Assert.AreEqual((3 * 2 + 3 * 17 * 3) * 3, drawing.BitmapBytes);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void OneBitTransferResolvesBothPaletteOrdersAndMatchesNativeMaskBlits(bool whiteFirst)
    {
        using var setup = new Probe(drawing: true);
        var drawing = setup.Services.State.Drawing!;
        ushort temporary = drawing.CreateCompatibleDC(0x103);
        ushort working = drawing.CreateCompatibleDC(0x103);
        ushort mask = drawing.CreateCompatibleBitmap(temporary, 3, 2);
        Assert.IsTrue(drawing.DeleteDC(temporary));
        Assert.AreEqual(Win16Drawing.DefaultBitmapHandle, drawing.SelectObject(working, mask));
        var args = DibArguments(setup);
        args[0] = working;
        args[1] = args[2] = 0;
        byte[] dib = BitmapResourceFixture.Dib(1);
        if (whiteFirst)
        {
            dib.AsSpan(40, 3).Fill(255);
            dib.AsSpan(44, 3).Clear();
        }
        setup.Guest.Write(new(Data, 0x404), dib[..48]);
        setup.Guest.Write(new(Stack, 0x650), dib[48..]);
        var code = new List<byte>();
        setup.EmitCall(code, "StretchDIBits", args);
        Assert.AreEqual((ushort)2, setup.Run(code).Ax);
        AssertFamilyReturns(setup);

        // Native Windows is a test-only oracle for DIB -> one-bit DDB -> display.
        using var native = new WindowsDrawingOracle(3, 2);
        nint memory = CreateCompatibleDC(native.Context);
        nint bitmap = CreateCompatibleBitmap(memory, 3, 2);
        try
        {
            Assert.AreNotEqual(nint.Zero, SelectObject(memory, bitmap));
            Assert.AreEqual(2, StretchDIBits(memory, 0, 0, 3, 2, 0, 0, 3, 2, dib[48..], dib[..48], 0, Win16Drawing.SourceCopy));
            Assert.IsTrue(BitBlt(native.Context, 0, 0, 3, 2, memory, 0, 0, Win16Drawing.SourceCopy));
            CollectionAssert.AreEqual(native.CopyRgb(), drawing.CopyBitmapPixels(mask));
        }
        finally
        {
            DeleteDC(memory);
            DeleteObject(bitmap);
        }

        // Use a nonblack backdrop and leave the sprite entirely black. Only covered pixels should disappear.
        var target = new PixelSurface(3, 2);
        drawing.Register(0x104, target);
        for (short y = 0; y < 2; y++)
        for (short x = 0; x < 3; x++) drawing.SetPixel(0x104, x, y, 0x332211);
        drawing.BitBlt(0x104, 0, 0, 3, 2, working, 0, 0, (uint)BitmapRasterOperation.SourceAnd);
        ushort sprite = drawing.CreateCompatibleBitmap(0x103, 3, 2);
        Assert.AreEqual(mask, drawing.SelectObject(working, sprite));
        drawing.BitBlt(0x104, 0, 0, 3, 2, working, 0, 0, (uint)BitmapRasterOperation.SourcePaint);
        byte[] expected = new byte[18];
        for (int i = whiteFirst ? 1 : 0; i < 6; i += 2)
            (expected[i * 3], expected[i * 3 + 1], expected[i * 3 + 2]) = (0x11, 0x22, 0x33);
        CollectionAssert.AreEqual(expected, target.CopyRgb());
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void MonochromeTargetsRejectColorBeforeAnyWrite(bool indexed)
    {
        using var setup = new Probe(drawing: true);
        var drawing = setup.Services.State.Drawing!;
        ushort dc = drawing.CreateCompatibleDC(0x103);
        ushort bitmap = drawing.CreateCompatibleBitmap(dc, 3, 2);
        drawing.SelectObject(dc, bitmap);
        var args = DibArguments(setup);
        args[0] = dc;
        args[1] = args[2] = 0;
        if (indexed)
        {
            byte[] dib = BitmapResourceFixture.Dib(1);
            dib[40] = 20; // The first pixel is still white. A partial write would be observable.
            setup.Guest.Write(new(Data, 0x404), dib[..48]);
            setup.Guest.Write(new(Stack, 0x650), dib[48..]);
        }
        AssertDibRejected(setup, args, "Monochrome StretchDIBits");
        CollectionAssert.AreEqual(new byte[18], drawing.CopyBitmapPixels(bitmap));
    }
}
