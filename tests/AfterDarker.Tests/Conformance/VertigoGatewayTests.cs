using AfterDarker.Core.Win16;
using AfterDarker.Runtime;

namespace AfterDarker.Tests.Conformance;

public sealed partial class Win16ImportGatewayTests
{
    [TestMethod]
    public void IndexedPieKeepsItsPaletteAfterDeselectionAndVoidAnimationPreservesRegisters()
    {
        using var setup = new Probe(drawing: true);
        var api = setup.Services;
        setup.Guest.Write(new(Data, 0x380), [0, 3, 2, 0, 10, 20, 30, 0, 10, 20, 30, 1]);
        setup.Guest.Write(new(Data, 0x400), [60, 70, 80, 0]);
        ushort palette = api.CreatePalette(new(Data, 0x380));
        // Creation precedes selection. The two identical RGB triples refer to different entries.
        ushort pen = api.CreatePen(0, 1, 0x01000001);
        ushort brush = api.CreateSolidBrush(0x01000001);
        var code = new List<byte> { 0xBA, 0xEF, 0xBE };
        setup.EmitCall(code, "SelectPalette", 0x103, palette, 0);
        setup.EmitCall(code, "SelectObject", 0x103, pen);
        setup.EmitCall(code, "SelectObject", 0x103, brush);
        // Center (3,3), east to north. Both the left bound and end Y are negative.
        setup.EmitCall(code, "Pie", 0x103, 0xFFFF, 0, 7, 6, 9, 3, 3, 0xFFFF);
        setup.EmitCall(code, "SelectPalette", 0x103, Win16Drawing.DefaultPaletteHandle, 0);
        setup.EmitCall(code, "AnimatePalette", palette, 1, 1, Data, 0x400);
        setup.Run(code);
        AssertFamilyReturns(setup);
        Assert.AreEqual((ushort)1, setup.Calls[3].After.Ax);
        var call = setup.Calls[^1];
        Assert.AreEqual(call.Before.Ax, call.After.Ax);
        Assert.AreEqual((ushort)0xBEEF, call.After.Dx);
        var pixels = setup.Surface.CopyRgb();
        CollectionAssert.AreEqual(new byte[] { 60, 70, 80 }, pixels.AsSpan((2 * 8 + 4) * 3, 3).ToArray());
        Assert.AreEqual((byte)0, pixels[(4 * 8 + 4) * 3]);
        Assert.AreEqual((byte)0, pixels[(2 * 8 + 1) * 3]);
        Assert.AreEqual(2L, setup.Surface.Revision);
    }

    [TestMethod]
    public void SameRgbOverwritesClippingAndHandleReuseDoNotRedirectPaletteAnimation()
    {
        using var setup = new Probe(drawing: true);
        var api = setup.Services;
        var drawing = api.State.Drawing!;
        setup.Guest.Write(new(Data, 0x380), [0, 3, 2, 0, 10, 20, 30, 0, 10, 20, 30, 1]);
        setup.Guest.Write(new(Data, 0x400), [60, 70, 80, 1, 90, 80, 70, 0]);
        ushort palette = api.CreatePalette(new(Data, 0x380));
        api.SelectPalette(0x103, palette, false);
        ushort indexed = api.CreateSolidBrush(0x01000001);
        drawing.FillRect(0x103, new(0, 0, 4, 1), indexed);
        drawing.FillRect(0x103, new(0, 0, 1, 1), api.CreateSolidBrush(0x001E140A));
        drawing.FillRect(0x103, new(1, 0, 2, 1), api.CreateSolidBrush(0x01000000));
        setup.Surface.WithClip(new(new(0, 0, 3, 1), false), surface => surface.Fill(new(2, 0, 4, 1), 0x001E140A));
        Assert.IsTrue(api.DeleteObject(indexed));
        Assert.AreEqual(1L, setup.Surface.Revision);
        Assert.Throws<InvalidOperationException>(() => api.AnimatePalette(palette, 0, 2, new(Data, 4092)));
        api.AnimatePalette(palette, 0, 2, new(Data, 0x400));
        CollectionAssert.AreEqual(new byte[] { 10, 20, 30, 10, 20, 30, 10, 20, 30, 90, 80, 70 },
            setup.Surface.CopyRgb()[..12]);
        var entries = drawing.CopyPaletteEntries(palette)!;
        Assert.AreEqual(new PaletteEntry16(10, 20, 30, 0), entries[0]);
        Assert.AreEqual(new PaletteEntry16(90, 80, 70, 1), entries[1]);
        api.SelectPalette(0x103, Win16Drawing.DefaultPaletteHandle, false);
        Assert.IsTrue(api.DeleteObject(palette));
        Assert.AreEqual(palette, api.CreatePalette(new(Data, 0x380)));
        api.AnimatePalette(palette, 1, 1, new(Data, 0x400));
        Assert.AreEqual(2L, setup.Surface.Revision);
    }

    [TestMethod]
    public void WideIndexedRectangleKeepsItsHollowInteriorAndCurrentPoint()
    {
        using var setup = new Probe(drawing: true);
        var drawing = setup.Services.State.Drawing!;
        drawing.SelectObject(0x103, drawing.CreatePen(0, 3, 0x0100000D)); // Stock red.
        drawing.SelectObject(0x103, Win16Drawing.NullBrushHandle);
        drawing.MoveTo(0x103, 2, 5);
        drawing.Rectangle(0x103, new(1, 0, 7, 6));
        Assert.AreEqual(0x00050002u, drawing.MoveTo(0x103, 0, 0));
        byte[] row = setup.Surface.CopyRgb();
        for (int x = 0; x < 8; x++)
            Assert.AreEqual(x is 3 or 4 ? 0 : 255, (int)row[(3 * 8 + x) * 3]);
    }

    [TestMethod]
    public void VertigoRecognizesOnlyItsFinalFixedPaletteBuffer()
    {
        var profile = new VertigoProfile();
        var block = new LocalAllocationSnapshot(0x990, new(0x28, 0x990), 948, 948, false, 0);
        var data = new byte[0x990 + 948];
        data[0x24] = data[0x872] = 0x90;
        data[0x25] = data[0x873] = 9;
        data[0x874] = 0x28;
        data[0x991] = 3;
        data[0x992] = 235;
        Assert.IsTrue(profile.OwnsFinalLocalBuffer(block, data));
        Assert.IsFalse(new ClocksProfile().OwnsFinalLocalBuffer(block, data));
        Assert.IsFalse(profile.OwnsFinalLocalBuffer(block with { RequestedBytes = 947 }, data));
        Assert.IsFalse(profile.OwnsFinalLocalBuffer(block with { Moveable = true }, data));
        foreach (int offset in new[] { 0x24, 0x872, 0x874, 0x990, 0x992 })
        {
            data[offset] ^= 1;
            Assert.IsFalse(profile.OwnsFinalLocalBuffer(block, data));
            data[offset] ^= 1;
        }
    }
}
