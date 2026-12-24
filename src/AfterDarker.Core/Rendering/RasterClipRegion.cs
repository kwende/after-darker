using AfterDarker.Core.Win16;

namespace AfterDarker.Core.Rendering;

/// <summary>Immutable coverage of a rectangle, ellipse or ordered bands of disjoint rectangles.</summary>
/// <remarks>Ellipse coverage uses pixel centers; this is a documented software approximation.
/// Selecting a region copies this value into the DC. It does not retain the guest region handle.</remarks>
public sealed record RasterClipRegion(Rectangle16 Bounds, bool Elliptic)
{
    // Sorted by vertical band, then left edge. All strips in one band share top and bottom.
    internal IReadOnlyList<Rectangle16>? Strips { get; private init; }
    internal ushort Complexity => IsEmpty ? (ushort)1 : Elliptic || Strips is not null ? (ushort)3 : (ushort)2;

    internal static RasterClipRegion FromPolygon(IReadOnlyList<Point16> points, bool winding) =>
        FromStrips(new PolygonScanlines(points, winding).BuildStrips());

    private static RasterClipRegion FromStrips(Rectangle16[] strips)
    {
        if (strips.Length == 0) return new(default, false);
        if (strips.Length == 1) return new(strips[0], false);
        var bounds = new Rectangle16(strips.Min(s => s.Left), strips[0].Top, strips.Max(s => s.Right), strips[^1].Bottom);
        return new(bounds, false) { Strips = Array.AsReadOnly(strips) };
    }

    internal bool Intersects(Rectangle16 rectangle)
    {
        int left = Math.Min(rectangle.Left, rectangle.Right), right = Math.Max(rectangle.Left, rectangle.Right);
        int top = Math.Min(rectangle.Top, rectangle.Bottom), bottom = Math.Max(rectangle.Top, rectangle.Bottom);
        bool Overlaps(Rectangle16 r) => left < r.Right && right > r.Left && top < r.Bottom && bottom > r.Top;
        if (IsEmpty || !Overlaps(Bounds)) return false;
        if (Elliptic) throw new NotSupportedException("RectInRegion requires rectangular or polygonal coverage.");
        return Strips is null || Strips.Any(Overlaps);
    }

    internal RasterClipRegion? Offset(short dx, short dy)
    {
        if (IsEmpty || (dx == 0 && dy == 0)) return this;
        if (Bounds.Left + dx < short.MinValue || Bounds.Right + dx > short.MaxValue ||
            Bounds.Top + dy < short.MinValue || Bounds.Bottom + dy > short.MaxValue) return null;

        Rectangle16 Move(Rectangle16 r) => new((short)(r.Left + dx), (short)(r.Top + dy),
            (short)(r.Right + dx), (short)(r.Bottom + dy));
        return this with
        {
            Bounds = Move(Bounds),
            Strips = Strips is null ? null : Array.AsReadOnly(Strips.Select(Move).ToArray())
        };
    }

    internal RasterClipRegion Combine(RasterClipRegion other, bool intersect)
    {
        if (Elliptic || other.Elliptic)
            throw new NotSupportedException("CombineRgn requires rectangular or polygonal inputs.");
        Rectangle16 a = Bounds, b = other.Bounds;
        short left = Math.Max(a.Left, b.Left), right = Math.Min(a.Right, b.Right);
        short top = Math.Max(a.Top, b.Top), bottom = Math.Min(a.Bottom, b.Bottom);
        if (left >= right || top >= bottom) return intersect ? new(default, false) : this;
        if (Strips is not null || other.Strips is not null)
            return FromStrips(RegionBands.Combine(Strips ?? [a], other.Strips ?? [b], intersect));
        if (intersect) return new(new(left, top, right, bottom), false);
        Rectangle16[] candidates = [
            new(a.Left, a.Top, a.Right, top),
            new(a.Left, top, left, bottom), new(right, top, a.Right, bottom),
            new(a.Left, bottom, a.Right, a.Bottom)
        ];
        var strips = candidates.Where(r => r.Left < r.Right && r.Top < r.Bottom).ToArray();
        return FromStrips(strips);
    }

    /// <summary>Reversed or zero extents define an empty region.</summary>
    public bool IsEmpty => Bounds.Left >= Bounds.Right || Bounds.Top >= Bounds.Bottom;

    /// <summary>Test a device pixel without applying the DC's logical window origin again.</summary>
    public bool Contains(int horizontal, int vertical)
    {
        if (horizontal < Bounds.Left || horizontal >= Bounds.Right || vertical < Bounds.Top || vertical >= Bounds.Bottom)
            return false;
        if (Strips is not null)
        {
            // A clip is queried once per pixel. Search the sorted bands without scanning all prior rows.
            int low = 0, high = Strips.Count - 1;
            while (low <= high)
            {
                int mid = (low + high) / 2;
                var r = Strips[mid];
                if (vertical < r.Top) high = mid - 1;
                else if (vertical >= r.Bottom) low = mid + 1;
                else if (horizontal < r.Left) high = mid - 1;
                else if (horizontal >= r.Right) low = mid + 1;
                else return true;
            }
            return false;
        }
        if (!Elliptic) return true;
        long width = Bounds.Right - Bounds.Left, height = Bounds.Bottom - Bounds.Top;
        long centeredX = 2L * horizontal + 1 - Bounds.Left - Bounds.Right;
        long centeredY = 2L * vertical + 1 - Bounds.Top - Bounds.Bottom;
        // Int128 keeps even extreme signed Win16 coordinates safe from overflow.
        return (Int128)centeredX * centeredX * height * height +
            (Int128)centeredY * centeredY * width * width <= (Int128)width * width * height * height;
    }
}
