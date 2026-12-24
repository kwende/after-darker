using AfterDarker.Core.Win16;

namespace AfterDarker.Core.Rendering;

public sealed partial class PixelSurface
{
    /// <summary>Copy a fixed-cell status line using the active DC clip and MM_TEXT origin.</summary>
    internal int TextOut(short x, short y, ReadOnlySpan<byte> text, uint foreground, uint background,
        bool opaque, Point16 origin)
    {
        // Validate the complete run before touching the destination.
        foreach (byte value in text)
            if (StatusFont.Rows((char)value).IsEmpty)
                throw new NotSupportedException($"TextOut does not support character 0x{value:X2}.");

        int changed = 0, left = x - origin.X;
        foreach (byte value in text)
        {
            var rows = StatusFont.Rows((char)value);
            for (int dy = 0; dy < StatusFont.Height; dy++)
            {
                int row = y - origin.Y + dy;
                if (row < 0 || row >= Height) continue;
                for (int dx = 0; dx < StatusFont.Advance; dx++)
                {
                    int column = left + dx;
                    if (column < 0 || column >= Width) continue;
                    bool ink = (rows[dy / 2] & (0x20 >> dx)) != 0;
                    if (!ink && !opaque) continue;
                    if (WriteMixedPixel((row * Width + column) * 3, ink ? foreground : background,
                        RasterMix.CopyPen)) changed++;
                }
            }
            left += StatusFont.Advance;
        }
        if (changed != 0 && Revision < long.MaxValue) Revision++;
        return changed;
    }
}
