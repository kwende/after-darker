using System.Buffers;
using AfterDarker.Core.Win16;

namespace AfterDarker.Core.Rendering;

public sealed partial class PixelSurface
{
    /// <summary>Fill a closed polygon using the default alternate coverage, then cover its cosmetic outline.</summary>
    public int Polygon(IReadOnlyList<Point16> points, uint? penColor, uint? brushColor,
        RasterMix mix = RasterMix.CopyPen, Point16 origin = default) =>
        Polygon(points, penColor, brushColor, mix, origin, winding: false);

    /// <summary>Apply the calling DC's fill rule to the same outline and brush coverage.</summary>
    /// <remarks>Coverage is collected first so XOR and other ROP2 modes touch each pixel only once.
    /// Integer scanlines and the existing line raster define our software edge policy; see bitmap-module-family.md.</remarks>
    internal int Polygon(IReadOnlyList<Point16> points, uint? penColor, uint? brushColor,
        RasterMix mix, Point16 origin, bool winding)
    {
        if (points.Count is < 2 or > 256) throw new ArgumentOutOfRangeException(nameof(points));
        byte[] coverage = ArrayPool<byte>.Shared.Rent(Width * Height);
        Array.Clear(coverage, 0, Width * Height);
        try
        {
            if (brushColor is not null)
            {
                var scan = new PolygonScanlines(points, winding);
                for (int row = 0; row < Height; row++)
                {
                    foreach (var run in scan.Row(row + origin.Y))
                    {
                        int left = Math.Clamp(run.Left - origin.X, 0, Width);
                        int right = Math.Clamp(run.Right - origin.X, 0, Width);
                        coverage.AsSpan(row * Width + left, right - left).Fill(1);
                    }
                }
            }
            if (penColor is not null)
                for (int edge = 0; edge < points.Count; edge++)
                {
                    Point16 first = points[edge], second = points[(edge + 1) % points.Count];
                    foreach (var pixel in CosmeticLineRasterizer.EnumeratePixels(first.X, first.Y, second.X, second.Y))
                    {
                        int column = pixel.X - origin.X, row = pixel.Y - origin.Y;
                        if (column >= 0 && column < Width && row >= 0 && row < Height) coverage[row * Width + column] = 2;
                    }
                }
            int changed = 0;
            for (int pixel = 0; pixel < Width * Height; pixel++)
                if (coverage[pixel] != 0 && WriteMixedPixel(pixel * 3,
                    coverage[pixel] == 2 ? penColor!.Value : brushColor!.Value, mix)) changed++;
            if (changed != 0 && Revision < long.MaxValue) Revision++;
            return changed;
        }
        finally { ArrayPool<byte>.Shared.Return(coverage); }
    }
}
