using System.Buffers;

namespace AfterDarker.Core.Rendering;

public sealed partial class PixelSurface
{
    /// <summary>Combine source, destination and optional brush pixels with a supported ROP3, preserving overlapping source pixels.</summary>
    /// <remarks>Bounds reads/writes to both surfaces, but only the destination's selected clip applies.
    /// Optional monochrome colors expand source zero/one before the ROP3 operation; ROP2 does not apply.</remarks>
    public int CopyRegion(PixelSurface source, int destinationX, int destinationY, int width, int height,
        int sourceX, int sourceY, BitmapRasterOperation operation = BitmapRasterOperation.SourceCopy, uint brushColor = 0,
        uint? monochromeZero = null, uint monochromeOne = 0xFFFFFF)
    {
        if (operation is not (BitmapRasterOperation.SourceCopy or BitmapRasterOperation.SourceAnd or BitmapRasterOperation.SourceInvert or BitmapRasterOperation.SourcePaint or BitmapRasterOperation.BrushThroughSourceMask))
            throw new NotSupportedException($"Unsupported bitmap raster operation {(uint)operation:X8}.");
        if (width < 0 || height < 0) throw new NotSupportedException("Negative BitBlt extents are not supported.");
        if (!ReferenceEquals(source, this))
            return CopyRgbRegion(source.pixels, source.Width, source.Height, destinationX, destinationY,
                width, height, sourceX, sourceY, operation, brushColor, monochromeZero, monochromeOne);

        // Only self-blits can overwrite pixels still needed by a later row or column.
        byte[] snapshot = ArrayPool<byte>.Shared.Rent(pixels.Length);
        try
        {
            pixels.CopyTo(snapshot, 0);
            return CopyRgbRegion(snapshot, Width, Height, destinationX, destinationY,
                width, height, sourceX, sourceY, operation, brushColor, monochromeZero, monochromeOne);
        }
        finally { ArrayPool<byte>.Shared.Return(snapshot); }
    }

    /// <summary>Decoded DIBs already own a detached, top-down RGB snapshot. Their colors are literal.</summary>
    internal int CopyDib(DecodedBitmap image, int destinationX, int destinationY) =>
        CopyRgbRegion(image.Rgb, image.Width, image.Height, destinationX, destinationY,
            image.Width, image.Height, 0, 0, BitmapRasterOperation.SourceCopy, 0, null, 0);

    private int CopyRgbRegion(ReadOnlySpan<byte> source, int sourceWidth, int sourceHeight,
        int destinationX, int destinationY, int width, int height, int sourceX, int sourceY,
        BitmapRasterOperation operation, uint brushColor, uint? monochromeZero, uint monochromeOne)
    {
        // Bound work by actual destination pixels, not the caller's requested extents.
        int firstColumn = Math.Max(0, Math.Max(-destinationX, -sourceX));
        int lastColumn = Math.Min(width, Math.Min(Width - destinationX, sourceWidth - sourceX));
        int firstRow = Math.Max(0, Math.Max(-destinationY, -sourceY));
        int lastRow = Math.Min(height, Math.Min(Height - destinationY, sourceHeight - sourceY));
        if (firstColumn >= lastColumn || firstRow >= lastRow) return 0;

        int changed = 0;
        for (int row = firstRow; row < lastRow; row++)
            for (int column = firstColumn; column < lastColumn; column++)
            {
                int sourceOffset = ((sourceY + row) * sourceWidth + sourceX + column) * 3;
                uint color = (uint)(source[sourceOffset] | source[sourceOffset + 1] << 8 | source[sourceOffset + 2] << 16);
                if (monochromeZero is uint zero) color = color == 0 ? zero : monochromeOne;
                int destinationOffset = ((destinationY + row) * Width + destinationX + column) * 3;
                uint destinationColor = (uint)(pixels[destinationOffset] | pixels[destinationOffset + 1] << 8 | pixels[destinationOffset + 2] << 16);
                uint result = operation switch
                {
                    BitmapRasterOperation.SourceCopy => color,
                    BitmapRasterOperation.SourceAnd => color & destinationColor,
                    BitmapRasterOperation.SourceInvert => color ^ destinationColor,
                    BitmapRasterOperation.SourcePaint => color | destinationColor,
                    // The source is a per-bit mask; zero preserves old pixels,
                    // one paints the DC's brush. This is ROP3, independent of ROP2.
                    _ => (color & brushColor) | (~color & destinationColor)
                };
                if (WriteMixedPixel(destinationOffset, result, RasterMix.CopyPen)) changed++;
            }
        if (changed != 0 && Revision < long.MaxValue) Revision++;
        return changed;
    }
}
