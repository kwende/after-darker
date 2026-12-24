using AfterDarker.Core.Win16;

namespace AfterDarker.Tests.Conformance;

public sealed partial class Win16ImportGatewayTests
{
    [TestMethod]
    public void InvalidCountAndModeDoNotDereferenceTheGuestPointerOrPublishARegion()
    {
        using var setup = new Probe(drawing: true);
        var code = new List<byte>();
        setup.EmitCall(code, "CreatePolygonRgn", 0, 0, 0xFFFF, 1);
        setup.EmitCall(code, "CreatePolygonRgn", 0, 0, 5, 0xFFFF);
        setup.Run(code);
        Assert.IsTrue(setup.Calls.All(c => c.Returned == 0));
        Assert.AreEqual(0, setup.Services.State.Drawing!.PeakRegionCount);
        AssertFamilyReturns(setup);
    }

    [TestMethod]
    public void PolygonQueriesUseSignedGuestCoordinatesAndACopiedClip()
    {
        using var setup = new Probe(drawing: true);
        // (-2,1), (6,1), (2,5). Reuse the original points for the output RECT.
        setup.Guest.Write(new(Data, 0x350), [254, 255, 1, 0, 6, 0, 1, 0, 2, 0, 5, 0]);
        var code = new List<byte> { 0xBA, 0x78, 0x56 };
        setup.EmitCall(code, "CreatePolygonRgn", Data, 0x350, 3, 1);
        setup.EmitCall(code, "GetRgnBox", 0x700, Data, 0x350);
        setup.EmitCall(code, "RectInRegionOld", 0x700, Data, 0x350);
        setup.EmitCall(code, "SelectClipRgn", 0x103, 0x700);
        setup.EmitCall(code, "OffsetRgn", 0x700, 0xFFFF, 0xFFFA);
        setup.EmitCall(code, "GetRgnBox", 0x700, Data, 0x370);
        setup.EmitCall(code, "RectInRegionOld", 0x700, Data, 0x350);
        setup.EmitCall(code, "DeleteObject", 0x700);
        var final = setup.Run(code);
        CollectionAssert.AreEqual(new uint[] { 0x700, 3, 1, 3, 3, 3, 0, 1 }, setup.Calls.Select(c => c.Returned).ToArray());
        Assert.AreEqual(new Rectangle16(-2, 1, 6, 5), Rectangle16.Decode(setup.Guest.Read(new(Data, 0x350), 8)));
        Assert.AreEqual(new Rectangle16(-3, -5, 5, -1), Rectangle16.Decode(setup.Guest.Read(new(Data, 0x370), 8)));
        Assert.AreEqual((ushort)0x5678, final.Dx);
        Assert.AreEqual((ushort)0x1000, final.Sp);
        AssertFamilyReturns(setup);
        var drawing = setup.Services.State.Drawing!;
        Assert.AreEqual(0, drawing.LiveRegionCount);
        Assert.AreEqual(0L, setup.Surface.Revision);
        Assert.AreEqual(0xFFu, drawing.SetPixel(0x103, 2, 4, 0xFF));
        Assert.AreEqual(uint.MaxValue, drawing.SetPixel(0x103, 5, 4, 0xFF));
    }

    [TestMethod]
    public void LogicalPointConversionAndFrameAndPolylinePreserveGuestState()
    {
        using var setup = new Probe(drawing: true);
        var d = setup.Services.State.Drawing!;
        d.SetWindowOrg(0x103, -2, 3);
        d.MoveTo(0x103, -7, -9);
        ushort region = d.CreateRegion(new(-2, 3, 6, 9), false);
        // Two POINTs share the byte layout of a RECT.
        setup.Guest.Write(new(Data, 0x350), new Rectangle16(-1, 4, 3, 4).Encode());
        var code = new List<byte> { 0xBA, 0x78, 0x56 };
        setup.EmitCall(code, "FrameRgn", 0x103, region, Win16Drawing.WhiteBrushHandle, 2, 1);
        setup.EmitCall(code, "Polyline", 0x103, Data, 0x350, 2);
        setup.EmitCall(code, "LPtoDP", 0x103, Data, 0x350, 2);
        setup.EmitCall(code, "FrameRgn", 0x103, region, Win16Drawing.WhiteBrushHandle, 0xFFFF, 1);
        setup.EmitCall(code, "Polyline", 0x103, Data, 0x350, 0xFFFF);
        setup.EmitCall(code, "LPtoDP", 0x103, Data, 0x350, 0xFFFF);
        var final = setup.Run(code);
        CollectionAssert.AreEqual(new uint[] { 1, 1, 1, 0, 0, 0 }, setup.Calls.Select(c => c.Returned).ToArray());
        Assert.AreEqual((ushort)0x5678, final.Dx);
        Assert.AreEqual((ushort)0x1000, final.Sp);
        AssertFamilyReturns(setup);
        Assert.AreEqual(new Rectangle16(1, 1, 5, 1), Rectangle16.Decode(setup.Guest.Read(new(Data, 0x350), 8)));
        Assert.AreEqual(0xFFF7FFF9u, d.MoveTo(0x103, 0, 0));
        Assert.AreEqual((48 - 16 - 1) * 3, setup.Surface.CopyRgb().Count(c => c == 255));
        Assert.IsTrue(d.DeleteObject(region));
    }

    [TestMethod]
    [DataRow("CreatePolygonRgn")]
    [DataRow("GetRgnBox")]
    [DataRow("RectInRegionOld")]
    [DataRow("LPtoDP")]
    [DataRow("Polyline")]
    public void InvalidPointOrRectangleIsRejectedBeforeMutation(string api)
    {
        using var setup = new Probe(drawing: true);
        var d = setup.Services.State.Drawing!;
        ushort handle = d.CreateRegion(new(0, 1, 2, 3), false);
        var code = new List<byte>();
        ushort[] arguments = api switch
        {
            "CreatePolygonRgn" => [Data, 0xFFC, 3, 1],
            "GetRgnBox" or "RectInRegionOld" => [handle, Data, 0xFFC],
            _ => [0x103, Data, 0xFFC, 3]
        };
        setup.EmitCall(code, api, arguments);
        var error = Assert.Throws<InvalidOperationException>(() => setup.Run(code));
        StringAssert.Contains(error.Message, api);
        Assert.AreEqual(1, d.LiveRegionCount);
        Assert.AreEqual(0L, setup.Surface.Revision);
        Assert.AreEqual((ushort)0, setup.Word(0xFFC));
    }
}
