using AfterDarker.Core.Rendering;
using AfterDarker.Core.Win16;

namespace AfterDarker.Tests.Conformance;

public sealed partial class Win16ImportGatewayTests
{
    [TestMethod]
    public void InputPollsAlwaysReportUpAndLeaveTheCallerIntact()
    {
        using var setup = new Probe();
        var code = new List<byte> { 0xBA, 0x78, 0x56 };
        setup.EmitCall(code, "GetAsyncKeyState", 1);
        setup.EmitCall(code, "GetAsyncKeyState", 0xFFFF);
        var final = setup.Run(code);
        Assert.IsTrue(setup.Calls.All(call => call.Returned == 0 && call.After.Ax == 0));
        Assert.AreEqual((ushort)0x5678, final.Dx);
        AssertFamilyReturns(setup);
    }

    [TestMethod]
    public void TwiceAroundTheSameRectangleSeparatesWindingFromAlternatePerDc()
    {
        using var setup = new Probe(drawing: true);
        var drawing = setup.Services.State.Drawing!;
        var second = new PixelSurface(8, 6);
        drawing.Register(0x104, second);
        byte[] loop = [1, 0, 1, 0, 6, 0, 1, 0, 6, 0, 5, 0, 1, 0, 5, 0];
        setup.Guest.Write(new(Data, 0x350), [.. loop, .. loop]);
        var code = new List<byte> { 0xBA, 0x78, 0x56 };
        setup.EmitCall(code, "SetPolyFillMode", 0x103, 2);
        setup.EmitCall(code, "SetPolyFillMode", 0x103, 0xFFFF);
        setup.EmitCall(code, "Polygon", 0x103, Data, 0x350, 8);
        setup.EmitCall(code, "Polygon", 0x104, Data, 0x350, 8);
        setup.EmitCall(code, "SetPolyFillMode", 0x103, 1);
        var final = setup.Run(code);
        CollectionAssert.AreEqual(new uint[] { 1, 0, 1, 1, 2 }, setup.Calls.Select(c => c.Returned).ToArray());
        Assert.AreEqual((ushort)0x5678, final.Dx);
        AssertFamilyReturns(setup);
        Assert.AreEqual((byte)255, setup.Surface.CopyRgb()[(2 * 8 + 3) * 3]);
        Assert.AreEqual(0L, second.Revision);
    }

    [TestMethod]
    public void CountedTextAtSegmentEndUsesSignedOriginClipAndBothColors()
    {
        using var setup = new Probe(drawing: true);
        var d = setup.Services.State.Drawing!;
        d.SetWindowOrg(0x103, -2, -1);
        d.MoveTo(0x103, 2, 3);
        d.SetTextColor(0x103, 0x0000FF);
        d.SetBkColor(0x103, 0x00FF00);
        d.SelectClipRgn(0x103, d.CreateRegion(new(1, 0, 4, 1), false));
        setup.Guest.Write(new(Data, 0xFFF), [(byte)'M']);
        var code = new List<byte> { 0xBA, 0x78, 0x56 };
        setup.EmitCall(code, "TextOut", 0x103, 0xFFFF, 0xFFFF, Data, 0xFFF, 1);
        setup.EmitCall(code, "TextOut", 0x103, 0, 0, 0, 0, 0xFFFF);
        setup.EmitCall(code, "TextOut", 0x103, 0, 0, 0, 0, 0);
        var final = setup.Run(code);
        CollectionAssert.AreEqual(new uint[] { 1, 0, 1 }, setup.Calls.Select(c => c.Returned).ToArray());
        Assert.AreEqual((ushort)0x5678, final.Dx);
        AssertFamilyReturns(setup);
        var expected = new byte[8 * 6 * 3];
        // Left margin, first stroke, gap. Everything else was clipped out.
        expected[4] = expected[6] = expected[10] = 255;
        CollectionAssert.AreEqual(expected, setup.Surface.CopyRgb());
        Assert.AreEqual(1L, setup.Surface.Revision);
        Assert.AreEqual(0x00030002u, d.MoveTo(0x103, 0, 0));
        d.SetBkMode(0x103, 1);
        d.SetBkColor(0x103, 0xFFFFFF);
        Assert.IsTrue(setup.Services.TextOut(0x103, -1, -1, new(Data, 0xFFF), 1));
        Assert.AreEqual(1L, setup.Surface.Revision);
        CollectionAssert.AreEqual(expected, setup.Surface.CopyRgb());
    }

    [TestMethod]
    [DataRow(0xFFF, 2)] // past the mapped end
    [DataRow(0xFFE, 2)] // unsupported second character
    [DataRow(0x300, 257)] // too long
    public void TextErrorsFailBeforeDrawingAnyPartOfTheLine(int offset, int length)
    {
        using var setup = new Probe(drawing: true);
        setup.Guest.Write(new(Data, 0xFFE), [(byte)'M', 0xFF]);
        var code = new List<byte>();
        setup.EmitCall(code, "TextOut", 0x103, 0, 0, Data, (ushort)offset, (ushort)length);
        var error = Assert.Throws<InvalidOperationException>(() => setup.Run(code));
        StringAssert.Contains(error.Message, "GDI!TextOut");
        Assert.AreEqual(0L, setup.Surface.Revision);
    }
}
