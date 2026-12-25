using AfterDarker.Core.Ne;
using AfterDarker.Core.Rendering;
using AfterDarker.Core.Win16;

namespace AfterDarker.Tests.Conformance;

public sealed partial class Win16ImportGatewayTests
{
    [TestMethod]
    public void SetTextAlignExchangesOneWordPerDcAndRejectsInvalidFields()
    {
        using var setup = new Probe(drawing: true);
        var drawing = setup.Services.State.Drawing!;
        ushort memory = drawing.CreateCompatibleDC(0x103);
        var code = new List<byte> { 0xBA, 0xEF, 0xBE };
        setup.EmitCall(code, "SetTextAlign", 0x103, 0x1F); // center, baseline, update
        setup.EmitCall(code, "SetTextAlign", memory, 0x0A); // right, bottom, no update
        setup.EmitCall(code, "SetTextAlign", 0x103, 4);
        setup.EmitCall(code, "SetTextAlign", 0x103, 16);
        setup.EmitCall(code, "SetTextAlign", 0x103, 32);
        setup.EmitCall(code, "SetTextAlign", 0xFFFF, 0);
        setup.EmitCall(code, "SetTextAlign", 0x103, 0);
        setup.EmitCall(code, "SetTextAlign", memory, 0);
        setup.Run(code);

        CollectionAssert.AreEqual(new ushort[] { 0, 0, 0xFFFF, 0xFFFF, 0xFFFF, 0xFFFF, 0x1F, 10 },
            setup.Calls.Select(c => c.After.Ax).ToArray());
        foreach (var call in setup.Calls)
        {
            Assert.AreEqual(new NeImport("GDI", 346, null), call.Binding.Import);
            Assert.AreEqual((ushort)0xBEEF, call.After.Dx);
            Assert.AreEqual(call.Before.Sp + 8, (int)call.After.Sp);
        }
        AssertFamilyReturns(setup);
    }

    [TestMethod]
    public void GetTextExtentCountsBytesAtTheSegmentBoundaryAndPacksHeightOverWidth()
    {
        using var setup = new Probe(drawing: true);
        var drawing = setup.Services.State.Drawing!;
        drawing.MoveTo(0x103, 4, 5);
        drawing.SetTextAlign(0x103, 0x1F);
        drawing.SelectClipRgn(0x103, drawing.CreateRegion(new(0, 0, 1, 1), false));
        setup.Guest.Write(new(Data, 0xFFD), [(byte)'M', 0, (byte)',']);
        var code = new List<byte>();
        setup.EmitCall(code, "GetTextExtent", 0x103, 0, 0, 0xFFFF);
        setup.EmitCall(code, "GetTextExtent", 0x103, 0, 0, 0);
        setup.EmitCall(code, "GetTextExtent", 0x103, Data, 0xF00, 256);
        setup.EmitCall(code, "GetTextExtent", 0x103, Data, 0xFFD, 3);
        var final = setup.Run(code);

        CollectionAssert.AreEqual(new uint[] { 0, 0, 0x000E0700, 0x000E0015 },
            setup.Calls.Select(c => c.Returned).ToArray());
        var call = setup.Calls[^1];
        Assert.AreEqual(new NeImport("GDI", 91, null), call.Binding.Import);
        CollectionAssert.AreEqual(new ushort[] { 0x103, Data, 0xFFD, 3 }, call.Arguments.ToArray());
        Assert.AreEqual((ushort)21, final.Ax);
        Assert.AreEqual((ushort)14, final.Dx);
        Assert.AreEqual(call.Before.Sp + 12, (int)call.After.Sp);
        AssertFamilyReturns(setup);
        Assert.AreEqual(0x00050004u, drawing.MoveTo(0x103, 0, 0));
        Assert.AreEqual(0L, drawing.OperationCount);
    }

    [TestMethod]
    [DataRow(0x103, 0xFFF, 2)]
    [DataRow(0x103, 0x300, 257)]
    [DataRow(0xFFFF, 0x300, 1)]
    public void ExtentChecksTheGuestRangeAndDcEvenWithFixedWidthCells(int hdc, int offset, int length)
    {
        using var setup = new Probe(drawing: true);
        var code = new List<byte>();
        setup.EmitCall(code, "GetTextExtent", (ushort)hdc, Data, (ushort)offset, (ushort)length);
        var error = Assert.Throws<InvalidOperationException>(() => setup.Run(code));
        StringAssert.Contains(error.Message, "GDI!GetTextExtent");
        Assert.AreEqual(0L, setup.Surface.Revision);
    }

    [TestMethod]
    [DataRow(0, 14, 16, 14)]   // left, top
    [DataRow(10, 7, 2, 14)]    // right, bottom
    [DataRow(30, 11, 4, 14)]   // center, baseline
    [DataRow(1, 14, 16, 21)]   // update left
    [DataRow(3, 7, 16, 7)]     // update right
    [DataRow(7, 11, 16, 14)]   // update center
    public void TextOutAlignsTheMeasuredCellAndUpdatesOnlyTheRequestedPosition(int flags, int left, int top, int nextX)
    {
        using var setup = new Probe(drawing: true);
        var drawing = setup.Services.State.Drawing!;
        var target = new PixelSurface(28, 32);
        drawing.Register(0x104, target);
        drawing.MoveTo(0x104, 14, 16);
        drawing.SetTextColor(0x104, 0xFFFFFF);
        drawing.SetBkMode(0x104, 1);
        setup.Guest.Write(new(Data, 0xFFF), [(byte)',']);
        var code = new List<byte>();
        setup.EmitCall(code, "SetTextAlign", 0x104, (ushort)flags);
        bool update = (flags & 1) != 0;
        setup.EmitCall(code, "TextOut", 0x104, (ushort)(update ? 99 : 14), (ushort)(update ? 99 : 16), Data, 0xFFF, 1);
        setup.Run(code);
        AssertFamilyReturns(setup);
        Assert.AreEqual(new Rectangle16((short)left, (short)top, (short)(left + 7), (short)(top + 14)),
            drawing.LastOperation!.Rectangle);
        var pixels = target.CopyRgb();
        Assert.AreEqual(6 * 3, pixels.Count(b => b == 255));
        Assert.AreEqual((byte)255, pixels[((top + 12) * 28 + left + 3) * 3]);
        Assert.AreEqual((uint)(16 << 16 | nextX), drawing.MoveTo(0x104, 0, 0));
    }

    [TestMethod]
    public void FailedTextOutDoesNotAdvanceCurrentPositionOrPaintAPrefix()
    {
        using var setup = new Probe(drawing: true);
        var drawing = setup.Services.State.Drawing!;
        drawing.MoveTo(0x103, 2, 3);
        drawing.SetTextAlign(0x103, 1);
        setup.Guest.Write(new(Data, 0xFFE), [(byte)'A', 0xFF]);
        Assert.Throws<NotSupportedException>(() => setup.Services.TextOut(0x103, 0, 0, new(Data, 0xFFE), 2));
        Assert.AreEqual(0x00030002u, drawing.MoveTo(0x103, 0, 0));
        Assert.AreEqual(0L, setup.Surface.Revision);
    }
}
