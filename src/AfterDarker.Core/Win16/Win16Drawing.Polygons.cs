using AfterDarker.Core.Rendering;

namespace AfterDarker.Core.Win16;

public sealed partial class Win16Drawing
{
    /// <summary>Polygon fill is DC state. CreatePolygonRgn still uses its own explicit mode.</summary>
    public ushort SetPolyFillMode(ushort hdc, short mode)
    {
        var context = RequireDeviceContext(hdc);
        if (mode is not (1 or 2)) return 0;
        ushort previous = context.PolygonFillMode;
        context.PolygonFillMode = (ushort)mode;
        return previous;
    }

    /// <summary>Connect successive points only. A repeated first point closes the path explicitly.</summary>
    public bool Polyline(ushort hdc, IReadOnlyList<Point16> points)
    {
        if (points.Count < 2) return false;
        if (points.Count > 256) throw new NotSupportedException("Polyline supports at most 256 points.");
        var context = RequireDeviceContext(hdc);
        var pen = SelectedPen(context);
        if (pen is null) return true;
        // Overlapping joins are idempotent in COPYPEN. Other mixes need joint coverage first.
        if (context.Mix != RasterMix.CopyPen)
            throw new NotSupportedException($"Polyline requires a copy pen (mix={context.Mix}).");
        int changed = context.Draw(surface =>
        {
            int total = 0;
            for (int i = 1; i < points.Count; i++)
            {
                Point16 a = points[i - 1], b = points[i];
                total += pen.Width > 1
                    ? surface.WideLine(a.X, a.Y, b.X, b.Y, pen.Color, context.Mix, context.WindowOrigin, pen.Width)
                    : surface.Line(a.X, a.Y, b.X, b.Y, pen.Color, context.Mix, context.WindowOrigin);
            }
            return total;
        });
        RecordOperation("Polyline", hdc, new(points.Min(p => p.X), points.Min(p => p.Y),
            points.Max(p => p.X), points.Max(p => p.Y)), changed);
        return true;
    }

    /// <summary>Close and fill a polygon without changing the DC's current drawing position.</summary>
    public bool Polygon(ushort hdc, IReadOnlyList<Point16> points)
    {
        Win16DeviceContext context = RequireDeviceContext(hdc);
        Win16Pen? pen = SelectedPen(context);
        if (pen is { Width: not 1 }) throw new NotSupportedException("Polygon supports null or cosmetic one-pixel pens.");
        int changed = context.Draw(surface => surface.Polygon(points, pen?.Color, SelectedBrushColor(context),
            context.Mix, context.WindowOrigin, winding: context.PolygonFillMode == 2));
        RecordOperation("Polygon", hdc, new(points.Min(point => point.X), points.Min(point => point.Y),
            points.Max(point => point.X), points.Max(point => point.Y)), changed);
        return true;
    }
}
