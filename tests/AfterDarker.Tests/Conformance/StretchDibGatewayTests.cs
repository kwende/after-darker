using AfterDarker.Core.Ne;
using AfterDarker.Core.Win16;
using AfterDarker.Tests.Fixtures;

namespace AfterDarker.Tests.Conformance;

public sealed partial class Win16ImportGatewayTests
{
    // The Windows fixture is 3x2 with a full 16-entry table and two four-byte padded rows.
    // Put the two parts at different offsets in different guest segments.
    private static ushort[] DibArguments(Probe setup, bool topDown = false)
    {
        byte[] dib = BitmapResourceFixture.Dib(4, topDown);
        dib[44] = 0x33; dib[45] = 0x22; dib[46] = 0x11; // BGR, easy to detect a reversed channel.
        setup.Guest.Write(new(Data, 0x404), dib[..104]);
        setup.Guest.Write(new(Stack, 0x650), dib[104..]);
        return [0x103, 1, 2, 3, 2, 0, 0, 3, 2, Stack, 0x650, Data, 0x404, 0, 0x00CC, 0x0020];
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void StretchDIBitsCopiesSeparateGuestSegmentsAndReturnsRowsEvenWhenUnchanged(bool topDown)
    {
        using var setup = new Probe(drawing: true);
        var drawing = setup.Services.State.Drawing!;
        ushort hdc = drawing.CreateCompatibleDC(0x103);
        ushort bitmap = drawing.CreateCompatibleBitmap(0x103, 3, 2);
        drawing.SelectObject(hdc, bitmap);
        drawing.SetWindowOrg(hdc, -1, 2);
        drawing.SetROP2(hdc, 7); // XOR must not affect SRCCOPY.
        var args = DibArguments(setup, topDown);
        args[0] = hdc;
        args[1] = 0xFFFF; // Signed destination X = -1, mapped to device column zero.
        var code = new List<byte> { 0xBA, 0xEF, 0xBE };
        setup.EmitCall(code, "StretchDIBits", args);
        setup.EmitCall(code, "StretchDIBits", args);
        var end = setup.Run(code);
        Assert.AreEqual(2, setup.Calls.Count);
        foreach (var call in setup.Calls)
        {
            Assert.AreEqual(new NeImport("GDI", 439, null), call.Binding.Import);
            Assert.AreEqual(Win16CallingConvention.Pascal, call.Binding.CallingConvention);
            Assert.AreEqual(32, call.Binding.ArgumentBytes);
            CollectionAssert.AreEqual(args, call.Arguments.ToArray());
            Assert.AreEqual((ushort)2, call.After.Ax);
            Assert.AreEqual((ushort)0xBEEF, call.After.Dx);
        }
        AssertFamilyReturns(setup);
        Assert.AreEqual((ushort)0x1000, end.Sp);
        Assert.AreEqual(new Win16Drawing.Operation("StretchDIBits", hdc, new(-1, 2, 2, 4), 0), drawing.LastOperation);
        // Neither releasing the source buffers nor modifying a diagnostic copy can change the bitmap.
        setup.Guest.Write(new(Data, 0x404), new byte[104]);
        setup.Guest.Write(new(Stack, 0x650), new byte[8]);
        byte[] expected = [17, 34, 51, 0, 0, 0, 17, 34, 51, 0, 0, 0, 17, 34, 51, 0, 0, 0];
        Array.Clear(drawing.CopyDevicePixels(hdc));
        CollectionAssert.AreEqual(expected, drawing.CopyDevicePixels(hdc));
        Assert.AreEqual(0L, setup.Surface.Revision);
        Assert.IsTrue(drawing.DeleteDC(hdc));
        Assert.IsTrue(drawing.DeleteObject(bitmap));
    }

    [TestMethod]
    [DataRow(-1, -1)]
    [DataRow(0, 0)]
    [DataRow(7, 5)]
    [DataRow(0, 12)]
    public void StretchDIBitsDestinationClippingMatchesNativeGdi(int x, int y)
    {
        using var setup = new Probe(drawing: true);
        var drawing = setup.Services.State.Drawing!;
        var args = DibArguments(setup);
        args[1] = unchecked((ushort)x);
        args[2] = unchecked((ushort)y);
        var code = new List<byte>();
        setup.EmitCall(code, "StretchDIBits", args);
        var end = setup.Run(code);
        using var native = new WindowsDrawingOracle(8, 6);
        int rows = WindowsDrawingOracle.StretchDIBits(native.Context, x, y, 3, 2, 0, 0, 3, 2,
            setup.Guest.Read(new(Stack, 0x650), 8), setup.Guest.Read(new(Data, 0x404), 104),
            0, Win16Drawing.SourceCopy);
        Assert.AreEqual(2, rows);
        Assert.AreEqual(rows, (int)end.Ax);
        CollectionAssert.AreEqual(native.CopyRgb(), setup.Surface.CopyRgb());
        Assert.AreEqual(1L, drawing.OperationCount);
    }

    [TestMethod]
    public void StretchDIBitsUsesSelectedClipAndLiteralOneBitColors()
    {
        using var setup = new Probe(drawing: true);
        var drawing = setup.Services.State.Drawing!;
        drawing.SetBkColor(0x103, 0x0000FF);
        drawing.SetTextColor(0x103, 0x00FF00);
        ushort clip = drawing.CreateRegion(new(1, 2, 2, 4), false);
        drawing.SelectClipRgn(0x103, clip);
        Assert.IsTrue(drawing.DeleteObject(clip));
        var args = DibArguments(setup);
        byte[] dib = BitmapResourceFixture.Dib(1);
        setup.Guest.Write(new(Data, 0x404), dib[..48]);
        setup.Guest.Write(new(Stack, 0x650), dib[48..]);
        var code = new List<byte>();
        setup.EmitCall(code, "StretchDIBits", args);
        Assert.AreEqual((ushort)2, setup.Run(code).Ax);
        byte[] expected = new byte[8 * 6 * 3];
        expected.AsSpan((2 * 8 + 1) * 3, 3).Fill(255);
        CollectionAssert.AreEqual(expected, setup.Surface.CopyRgb());
        Assert.AreEqual(1, drawing.LastOperation!.ChangedPixels);
    }

    [TestMethod]
    [DataRow(0, 0xFFFF, "Unknown HDC")]
    [DataRow(3, 4, "1:1")]
    [DataRow(4, 0xFFFE, "1:1")]
    [DataRow(5, 1, "1:1")]
    [DataRow(7, 0, "1:1")]
    [DataRow(9, 0xFFF8, "Invalid guest read")]
    [DataRow(10, 4089, "Invalid guest read")]
    [DataRow(10, 65535, "segment boundary")]
    [DataRow(11, 0, "Invalid guest read")]
    [DataRow(12, 4094, "Invalid guest read")]
    [DataRow(13, 1, "DIB_RGB_COLORS")]
    [DataRow(14, 0, "SRCCOPY")]
    [DataRow(15, 0, "SRCCOPY")]
    public void StretchDIBitsUnsupportedArgumentsFailBeforeDrawing(int word, int value, string reason)
    {
        using var setup = new Probe(drawing: true);
        var args = DibArguments(setup);
        args[word] = (ushort)value;
        AssertDibRejected(setup, args, reason);
    }

    [TestMethod]
    [DataRow(4, 4, "complete 4x2")]
    [DataRow(16, 1, "BI_RGB")]
    [DataRow(32, 17, "palette size")]
    [DataRow(32, 1, "missing palette entry")]
    public void StretchDIBitsMalformedDataCannotPartiallyDraw(int offset, int value, string reason)
    {
        using var setup = new Probe(drawing: true);
        var args = DibArguments(setup);
        setup.Guest.Write(new(Data, (ushort)(0x404 + offset)), [(byte)value]);
        AssertDibRejected(setup, args, reason);
    }

    [TestMethod]
    public void StretchDIBitsValidatesEntireTableEvenWhenTheHeaderFits()
    {
        using var setup = new Probe(drawing: true);
        var args = DibArguments(setup);
        args[12] = 4096 - 40;
        setup.Guest.Write(new(Data, args[12]), BitmapResourceFixture.Dib(4)[..40]);
        AssertDibRejected(setup, args, "Invalid guest read");
    }

    private static void AssertDibRejected(Probe setup, ushort[] args, string reason)
    {
        var code = new List<byte>();
        setup.EmitCall(code, "StretchDIBits", args);
        var error = Assert.Throws<InvalidOperationException>(() => setup.Run(code));
        StringAssert.Contains(error.Message, "GDI!StretchDIBits (#439)");
        StringAssert.Contains(error.Message, reason);
        Assert.AreEqual(0L, setup.Surface.Revision);
        Assert.AreEqual(0L, setup.Services.State.Drawing!.OperationCount);
        Assert.AreEqual(0, setup.Calls.Count);
    }
}
