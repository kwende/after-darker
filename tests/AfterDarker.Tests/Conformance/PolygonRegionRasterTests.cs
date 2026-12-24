using AfterDarker.Core.Rendering;
using AfterDarker.Core.Win16;
using Native = AfterDarker.Tests.Conformance.WindowsDrawingOracle;

namespace AfterDarker.Tests.Conformance;

/// <summary>Modern Windows GDI is a test oracle. No private module or native renderer is required by Core.</summary>
[TestClass]
[TestCategory("Conformance")]
public sealed class PolygonRegionRasterTests
{
    [TestMethod]
    public void FirstOffscreenPolygonRetainsItsEntireInterior()
    {
        Point16[] points = [new(-3, -383), new(-93, -260), new(52, -213), new(-3, -289), new(-3, -383)];
        var surface = new PixelSurface(150, 175);
        var drawing = new Win16Drawing();
        drawing.Register(1, surface);
        ushort handle = drawing.CreatePolygonRgn(points, 1);
        drawing.FillRgn(1, handle, Win16Drawing.WhiteBrushHandle);
        Assert.AreEqual(0L, surface.Revision);
        Assert.AreEqual((ushort)3, drawing.GetRgnBox(handle, out var bounds));
        Assert.AreEqual(new Rectangle16(-93, -381, 52, -213), bounds);
        drawing.SetWindowOrg(1, -95, -384);
        drawing.FillRgn(1, handle, Win16Drawing.WhiteBrushHandle);
        var rgb = surface.CopyRgb();
        Assert.AreEqual(8402 * 3, rgb.Count(b => b != 0));
        nint native = NativePolygon(points, 1);
        try { ComparePixels(native, surface, -95, -384); }
        finally { Native.DeleteObject(native); }
    }

    [TestMethod]
    [DataRow(1, 1)]
    [DataRow(1, 4)]
    [DataRow(2, 1)]
    [DataRow(2, 4)]
    public void CrossingsAndAliasedBandOperationsMatchWindows(int fill, int combine)
    {
        var random = new Random(9307);
        Point16[] Sample() => Enumerable.Range(0, random.Next(3, 14))
            .Select(_ => new Point16((short)random.Next(-12, 13), (short)random.Next(-12, 13))).ToArray();

        for (int i = 0; i < 64; i++)
        {
            var a = Sample();
            var b = Sample();
            var surface = new PixelSurface(26, 26);
            var drawing = new Win16Drawing();
            drawing.Register(1, surface);
            ushort first = drawing.CreatePolygonRgn(a, (short)fill);
            ushort second = drawing.CreatePolygonRgn(b, (short)fill);
            nint x = NativePolygon(a, fill), y = NativePolygon(b, fill);
            try
            {
                ushort dest = i % 2 == 0 ? first : second;
                nint nativeDest = i % 2 == 0 ? x : y;
                int expected = Native.CombineRgn(nativeDest, x, y, combine);
                Assert.AreEqual(expected, (int)drawing.CombineRgn(dest, first, second, (ushort)combine), $"case {i}");
                Assert.AreEqual(Native.GetRgnBox(nativeDest, out var rect), (int)drawing.GetRgnBox(dest, out var bounds));
                Assert.AreEqual(new Rectangle16((short)rect.Left, (short)rect.Top, (short)rect.Right, (short)rect.Bottom), bounds);
                var query = new Native.NativeRect(-3, 2, 1, 4);
                Assert.AreEqual(Native.RectInRegion(nativeDest, ref query), drawing.RectInRegion(dest, new(-3, 2, 1, 4)));
                Assert.AreEqual(expected, (int)drawing.OffsetRgn(dest, 13, 13));
                Assert.AreEqual(expected, (int)drawing.SelectClipRgn(1, dest));
                Assert.IsTrue(drawing.DeleteObject(first));
                Assert.IsTrue(drawing.DeleteObject(second));
                drawing.FillRect(1, new(0, 0, 26, 26), Win16Drawing.WhiteBrushHandle);
                ComparePixels(nativeDest, surface, -13, -13);
            }
            finally { Native.DeleteObject(x); Native.DeleteObject(y); }
        }
    }

    [TestMethod]
    [DataRow(1, 1)]
    [DataRow(2, 10)]
    [DataRow(4, 3)]
    public void ConcaveInsideFramesMatchWindowsEvenWhenClipped(int dx, int dy)
    {
        Point16[] points = [new(-5, 7), new(40, 12), new(30, 21), new(40, 40), new(2, 35)];
        using var native = new Native(44, 42);
        var h = NativePolygon(points, 1);
        try { Assert.IsTrue(Native.FrameRgn(native.Context, h, native.Brush(0xFF), dx, dy)); }
        finally { Native.DeleteObject(h); }

        var surface = new PixelSurface(44, 42);
        var drawing = new Win16Drawing();
        drawing.Register(1, surface);
        var region = drawing.CreatePolygonRgn(points, 1);
        Assert.IsTrue(drawing.FrameRgn(1, region, drawing.CreateSolidBrush(0xFF), (short)dx, (short)dy));
        CollectionAssert.AreEqual(native.CopyRgb(), surface.CopyRgb());
    }

    [TestMethod]
    [DataRow(1)]
    [DataRow(2)]
    [DataRow(3)]
    public void OpenPolylineHasNoClosingEdgeAndStaysWithinOnePixelOfNative(int width)
    {
        Point16[] points = [new(2, 6), new(36, 9), new(35, 31), new(10, 40), new(9, 20)];
        using var native = new Native(44, 44);
        native.Pen(width, 0xFF);
        Assert.IsTrue(Native.Polyline(native.Context, points.Select(p => new Native.NativePoint(p.X, p.Y)).ToArray(), points.Length));
        var surface = new PixelSurface(44, 44);
        var drawing = new Win16Drawing();
        drawing.Register(1, surface);
        drawing.SelectObject(1, drawing.CreatePen(0, (short)width, 0xFF));
        Assert.IsTrue(drawing.Polyline(1, points));
        var actual = surface.CopyRgb();
        var expected = native.CopyRgb();
        Assert.AreEqual(0, actual[(13 * 44 + 6) * 3]);
        if (width == 1) CollectionAssert.AreEqual(expected, actual);
        else
        {
            CheckNearby(expected, actual);
            CheckNearby(actual, expected);
        }

        static void CheckNearby(byte[] first, byte[] second)
        {
            for (int i = 0; i < first.Length; i += 3)
            {
                if (first[i] == 0 || second[i] != 0) continue;
                int x = i / 3 % 44, y = i / 3 / 44;
                bool found = false;
                for (int row = Math.Max(0, y - 1); row <= Math.Min(43, y + 1); row++)
                    for (int col = Math.Max(0, x - 1); col <= Math.Min(43, x + 1); col++)
                        found |= second[(row * 44 + col) * 3] != 0;
                Assert.IsTrue(found, $"Unmatched stroke at ({x},{y})");
            }
        }
    }

    private static nint NativePolygon(Point16[] points, int fill)
    {
        var handle = Native.CreatePolygonRgn(points.Select(p => new Native.NativePoint(p.X, p.Y)).ToArray(), points.Length, fill);
        Assert.AreNotEqual(nint.Zero, handle);
        return handle;
    }

    private static void ComparePixels(nint expected, PixelSurface surface, int offsetX, int offsetY)
    {
        byte[] rgb = surface.CopyRgb();
        for (int y = 0; y < surface.Height; y++)
            for (int x = 0; x < surface.Width; x++)
                if (Native.PtInRegion(expected, x + offsetX, y + offsetY) != (rgb[3 * (y * surface.Width + x)] != 0))
                    Assert.Fail($"Coverage differs at ({x + offsetX},{y + offsetY}).");
    }
}
