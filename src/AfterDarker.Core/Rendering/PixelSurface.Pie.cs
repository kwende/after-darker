using AfterDarker.Core.Win16;

namespace AfterDarker.Core.Rendering;

public sealed partial class PixelSurface
{
    /// <summary>One solid sector, including its two one-pixel radial edges. See docs/research/vertigo.md.</summary>
    internal int Pie(Rectangle16 bounds, Point16 start, Point16 end, uint color, Point16 origin)
    {
        // Screen Y grows downward. Negate it so a positive cross product is
        // counterclockwise. Use long products even with signed Win16 inputs.
        int cx = (bounds.Left + bounds.Right) / 2, cy = (bounds.Top + bounds.Bottom) / 2;
        long ax = start.X - cx, ay = cy - start.Y;
        long bx = end.X - cx, by = cy - end.Y;
        long sweep = ax * by - ay * bx;
        bool major = sweep < 0 || (sweep == 0 && ax * bx + ay * by > 0);
        long edgeA = Math.Max(Math.Abs(ax), Math.Abs(ay)) / 2;
        long edgeB = Math.Max(Math.Abs(bx), Math.Abs(by)) / 2;

        var rows = EllipseRasterizer.BuildRows(bounds, 1, Height, origin);
        int changed = 0;
        for (int y = 0; y < rows.Length; y++)
        {
            long dy = cy - origin.Y - y;
            var row = rows[y];
            for (int x = Math.Max(0, row.Left); x <= Math.Min(Width - 1, row.Right); x++)
            {
                long dx = x + origin.X - cx;
                // Minor sectors intersect the two half-planes. Reflex sectors
                // take their union. Allow half a pixel along each radial edge.
                bool afterStart = ax * dy - ay * dx >= -edgeA;
                bool beforeEnd = dx * by - dy * bx >= -edgeB;
                if (!(major ? afterStart || beforeEnd : afterStart && beforeEnd)) continue;
                if (WriteMixedPixel((y * Width + x) * 3, color, RasterMix.CopyPen)) changed++;
            }
        }
        if (changed != 0 && Revision < long.MaxValue) Revision++;
        return changed;
    }
}
