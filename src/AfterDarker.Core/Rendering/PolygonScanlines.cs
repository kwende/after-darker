using AfterDarker.Core.Win16;

namespace AfterDarker.Core.Rendering;

/// <summary>Integer scan conversion shared by Polygon and CreatePolygonRgn. No outline or viewport here.</summary>
/// <remarks>See docs/research/penrose-regions.md for the edge rule and native comparisons.</remarks>
internal sealed class PolygonScanlines
{
    private readonly IReadOnlyList<Point16> points;
    private readonly bool winding;
    private readonly (int X, int Direction)[] crossings;
    private readonly Rectangle16[] spans;

    internal PolygonScanlines(IReadOnlyList<Point16> points, bool winding)
    {
        if (points.Count is < 2 or > 256) throw new ArgumentOutOfRangeException(nameof(points));
        this.points = points;
        this.winding = winding;
        crossings = new (int, int)[points.Count];
        spans = new Rectangle16[points.Count / 2];
    }

    /// <summary>Disjoint left-inclusive, right-exclusive runs. The next call reuses the buffer.</summary>
    internal ReadOnlySpan<Rectangle16> Row(int y)
    {
        int count = 0;
        Point16 a = points[^1];
        for (int i = 0; i < points.Count; i++)
        {
            Point16 b = points[i];
            // Include the top and exclude the bottom. This also skips horizontal edges.
            if (y >= Math.Min(a.Y, b.Y) && y < Math.Max(a.Y, b.Y))
            {
                Point16 top = a.Y < b.Y ? a : b, bottom = a.Y < b.Y ? b : a;
                long numerator = (long)(y - top.Y) * (bottom.X - top.X);
                int height = bottom.Y - top.Y;
                // Ceiling of the rational crossing. C# division already rounds negative values up.
                int x = top.X + (int)(numerator / height) + (numerator % height > 0 ? 1 : 0);
                crossings[count++] = (x, a.Y < b.Y ? 1 : -1);
            }
            a = b;
        }

        Array.Sort(crossings, 0, count);
        int written = 0, depth = 0;
        short left = 0;
        for (int i = 0; i < count;)
        {
            // Process coincident edges together. A change of depth need not change coverage.
            short x = (short)crossings[i].X;
            bool inside = IsInside(depth);
            do { depth += crossings[i++].Direction; } while (i < count && crossings[i].X == x);
            if (!inside && IsInside(depth)) left = x;
            if (inside && !IsInside(depth)) spans[written++] = new(left, (short)y, x, (short)(y + 1));
        }
        return spans.AsSpan(0, written);
    }

    private bool IsInside(int depth) => winding ? depth != 0 : (depth & 1) != 0;

    /// <summary>Coalesce adjacent rows with identical intervals, preserving holes and signed coordinates.</summary>
    internal Rectangle16[] BuildStrips()
    {
        int top = points.Min(p => p.Y), bottom = points.Max(p => p.Y);
        // Region construction has no surface to bound the work. Limit both the scan and retained data.
        if ((bottom - top) * points.Count > 1_048_576)
            throw new NotSupportedException("CreatePolygonRgn exceeded the edge scan budget.");

        var bands = new RegionBands();
        for (int y = top; y < bottom; y++) bands.Append(Row(y));
        return bands.ToArray();
    }
}
