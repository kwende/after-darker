using AfterDarker.Core.Rendering;
using AfterDarker.Core.Win16;

namespace AfterDarker.Tests.Unit;

[TestClass]
[TestCategory("Unit")]
public sealed class PolygonRegionTests
{
    [TestMethod]
    public void DoubleTraversalCancelsOnlyInAlternateMode()
    {
        Point16[] twice = [new(-2, 1), new(5, 1), new(5, 7), new(-2, 7),
            new(-2, 1), new(5, 1), new(5, 7), new(-2, 7)];
        var d = new Win16Drawing();
        var alternate = d.CreatePolygonRgn(twice, 1);
        var winding = d.CreatePolygonRgn(twice, 2);
        Assert.AreEqual((ushort)1, d.GetRgnBox(alternate, out var empty));
        Assert.AreEqual(default, empty);
        Assert.AreEqual((ushort)2, d.GetRgnBox(winding, out var full));
        Assert.AreEqual(new Rectangle16(-2, 1, 5, 7), full);
        Assert.IsTrue(d.RectInRegion(winding, new(-5, 2, 0, 3)));
        Assert.IsFalse(d.RectInRegion(winding, new(5, 2, 7, 4)));
        Assert.AreEqual((ushort)0, d.OffsetRgn(winding, short.MaxValue, 0));
        d.GetRgnBox(winding, out var unchanged);
        Assert.AreEqual(full, unchanged);
    }

    [TestMethod]
    public void DrawingAreaBelongsToHostAndOnlyGuestHandlesCanBeDestinations()
    {
        var d = new Win16Drawing();
        d.Register(1, new PixelSurface(12, 8));
        var area = d.RegisterDrawingArea(1);
        Assert.AreEqual(0, d.LiveRegionCount);
        Assert.AreEqual(0, d.PeakRegionCount);
        Assert.IsFalse(d.DeleteObject(area));
        Assert.AreEqual((ushort)0, d.OffsetRgn(area, 1, 1));
        Assert.AreEqual((ushort)0, d.CombineRgn(area, area, area, 4));
        Assert.AreEqual((ushort)2, d.GetRgnBox(area, out var bounds));
        Assert.AreEqual(new Rectangle16(0, 0, 12, 8), bounds);
        Assert.Throws<InvalidOperationException>(() => d.RegisterDrawingArea(1));
        var tile = d.CreatePolygonRgn([new(-9, 0), new(8, 0), new(8, 8)], 1);
        Assert.AreEqual((ushort)3, d.CombineRgn(tile, area, tile, 1));
        Assert.AreEqual((ushort)3, d.SelectClipRgn(1, tile));
        Assert.Throws<NotSupportedException>(() => d.ScrollDC(1, 1, 1, null, null, 0, false, out _));
        Assert.IsTrue(d.DeleteObject(tile));
        Assert.AreEqual(0, d.LiveRegionCount);
    }

    [TestMethod]
    public void InvalidOrExpensivePolygonsDoNotPublishHandles()
    {
        var d = new Win16Drawing();
        Assert.AreEqual((ushort)0, d.CreatePolygonRgn([new(1, 1)], 1));
        Assert.AreEqual((ushort)0, d.CreatePolygonRgn([new(1, 1), new(3, 4)], 3));
        var tall = new Point16[256];
        tall[0] = new(0, short.MinValue);
        tall[1] = new(0, short.MaxValue);
        Assert.Throws<NotSupportedException>(() => d.CreatePolygonRgn(tall, 1));
        Assert.AreEqual(0, d.LiveRegionCount);
        var extreme = d.CreatePolygonRgn([new(short.MinValue, short.MinValue), new(short.MaxValue, short.MinValue),
            new(short.MaxValue, short.MaxValue)], 1);
        Assert.AreEqual((ushort)3, d.GetRgnBox(extreme, out var bounds));
        Assert.AreEqual(new Rectangle16(short.MinValue, short.MinValue, short.MaxValue, short.MaxValue), bounds);
    }

    [TestMethod]
    public void SubtractionPreservesAPolygonHoleAndChecksActualCoverage()
    {
        var d = new Win16Drawing();
        var region = d.CreateRegion(new(0, 0, 15, 15), false);
        var hole = d.CreatePolygonRgn([new(7, 1), new(13, 7), new(7, 13), new(1, 7)], 1);
        Assert.AreEqual((ushort)3, d.CombineRgn(region, region, hole, 4));
        Assert.IsFalse(d.RectInRegion(region, new(6, 6, 8, 8)));
        Assert.IsTrue(d.RectInRegion(region, new(0, 3, 4, 9)));
        Assert.AreEqual((ushort)1, d.CombineRgn(region, region, hole, 1));
    }
}
