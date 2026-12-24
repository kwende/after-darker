using System.Buffers;
using AfterDarker.Core.Win16;

namespace AfterDarker.Core.Rendering;

public sealed partial class PixelSurface
{
    /// <summary>Paint covered pixels, optionally keeping only the inside border of the region.</summary>
    /// <remarks>A frame is the region minus its erosion by a rectangle. Count covered pixels in
    /// each window using a summed-area table, including offscreen neighbors. Only the final writes
    /// see the DC clip, so clipping never creates a spurious border. See docs/research/penrose-regions.md.</remarks>
    internal int PaintRegion(RasterClipRegion region, uint color, Point16 origin, int dx = 0, int dy = 0)
    {
        var bounds = region.Bounds;
        int left = Math.Max(0, bounds.Left - origin.X), right = Math.Min(Width, bounds.Right - origin.X);
        int top = Math.Max(0, bounds.Top - origin.Y), bottom = Math.Min(Height, bounds.Bottom - origin.Y);
        if (left >= right || top >= bottom) return 0;

        int stride = right - left + 2 * dx + 1, rows = bottom - top + 2 * dy + 1;
        int[]? sums = null;
        int changed = 0;
        try
        {
            if (dx != 0 || dy != 0)
            {
                sums = ArrayPool<int>.Shared.Rent(stride * rows);
                Array.Clear(sums, 0, stride);
                for (int y = 1; y < rows; y++)
                {
                    int offset = y * stride, total = 0;
                    sums[offset] = 0;
                    for (int x = 1; x < stride; x++)
                    {
                        if (region.Contains(left + origin.X + x - 1 - dx, top + origin.Y + y - 1 - dy)) total++;
                        sums[offset + x] = sums[offset - stride + x] + total;
                    }
                }
            }

            int w = 2 * dx + 1, h = 2 * dy + 1;
            for (int y = top; y < bottom; y++)
                for (int x = left; x < right; x++)
                {
                    if (!region.Contains(x + origin.X, y + origin.Y)) continue;
                    if (sums is not null)
                    {
                        int a = (y - top) * stride + x - left, b = a + h * stride;
                        int covered = sums[b + w] - sums[b] - sums[a + w] + sums[a];
                        if (covered == w * h) continue;
                    }
                    if (WriteMixedPixel((y * Width + x) * 3, color, RasterMix.CopyPen)) changed++;
                }
            if (changed != 0 && Revision < long.MaxValue) Revision++;
            return changed;
        }
        finally
        {
            if (sums is not null) ArrayPool<int>.Shared.Return(sums);
        }
    }
}
