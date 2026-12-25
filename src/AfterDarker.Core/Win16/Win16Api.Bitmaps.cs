using AfterDarker.Core.Ne;
using AfterDarker.Core.Rendering;

namespace AfterDarker.Core.Win16;

public sealed partial class Win16Api
{
    /// <summary>GetObject returns a WORD entry count for a logical palette or a complete BITMAP16.</summary>
    public ushort GetObject(ushort handle, short length, FarPointer16 destination)
    {
        if (length < 2 || destination.Selector == 0) return 0;
        int size = Drawing.PaletteSize(handle);
        if (size > 0)
        {
            State.Memory.Write(destination, [(byte)size, (byte)(size >> 8)]);
            return 2;
        }
        if (length < 14 || Drawing.BitmapDescriptor(handle) is not { } descriptor) return 0;
        State.Memory.Write(destination, descriptor);
        return (ushort)descriptor.Length;
    }

    /// <summary>GDI #439. Copy a complete, unscaled RGB DIB and return the number of source scanlines.</summary>
    /// <remarks>Both guest ranges are independently checked. The color table follows the header, but
    /// the packed rows need not even share its selector. See docs/win16-implementations.md#stretchdibits.</remarks>
    public ushort StretchDIBits(ushort hdc, short destinationX, short destinationY, short width, short height,
        short sourceX, short sourceY, short sourceWidth, short sourceHeight,
        FarPointer16 bits, FarPointer16 info, ushort usage, uint operation)
    {
        if (operation != Win16Drawing.SourceCopy || usage != 0)
            throw new NotSupportedException($"StretchDIBits requires SRCCOPY and DIB_RGB_COLORS, got {operation:X8} and {usage}.");
        if (sourceX != 0 || sourceY != 0 || width <= 0 || height <= 0 || width != sourceWidth || height != sourceHeight)
            throw new NotSupportedException($"StretchDIBits requires a positive 1:1 copy from (0,0), got " +
                $"({sourceX},{sourceY}) {sourceWidth}x{sourceHeight} to {width}x{height}.");

        int headerSize = DibBitmapDecoder.ReadHeaderSize(State.Memory.Read(info, sizeof(uint)));
        var layout = DibBitmapDecoder.ReadLayout(State.Memory.Read(info, headerSize));
        if (layout.Width != width || layout.Height != height)
            throw new NotSupportedException($"StretchDIBits requires the complete {layout.Width}x{layout.Height} DIB, got {width}x{height}.");
        if (bits.Offset + layout.PixelBytes > IGuestSegmentPool.SegmentBytes)
            throw new NotSupportedException("StretchDIBits packed rows cross a guest segment boundary.");

        var image = DibBitmapDecoder.Decode(layout, State.Memory.Read(info, layout.InfoBytes),
            State.Memory.Read(bits, layout.PixelBytes));
        Drawing.CopyDib(hdc, destinationX, destinationY, image);
        // Clipping and repeated identical writes affect ChangedPixels, not the submitted scanline count.
        return (ushort)image.Height;
    }

    /// <summary>GDI #7 returns the previous stretch mode, or zero for an invalid DC or mode.</summary>
    public ushort SetStretchBltMode(ushort hdc, short mode) => Drawing.SetStretchBltMode(hdc, mode);

    /// <summary>Create a guest memory DC; it needs a selected bitmap before rendering.</summary>
    public ushort CreateCompatibleDC(ushort sourceHdc) => Drawing.CreateCompatibleDC(sourceHdc);
    /// <summary>GDI #48 creates an unselected bitmap with an explicit format. See docs/win16-implementations.md#createbitmap.</summary>
    public ushort CreateBitmap(short width, short height, byte planes, byte bitsPerPixel, FarPointer16 bits)
    {
        if (planes != 1 || bitsPerPixel != 1)
            throw new NotSupportedException($"CreateBitmap requires one plane and one bit per pixel, got {planes} and {bitsPerPixel}.");
        if (bits != default)
            throw new NotSupportedException($"CreateBitmap initial bits at {bits} are unsupported.");
        return Drawing.CreateBlankBitmap(width, height, monochrome: true);
    }

    /// <summary>Create a bitmap in the source DC format without selecting it.</summary>
    public ushort CreateCompatibleBitmap(ushort sourceHdc, ushort width, ushort height) => Drawing.CreateCompatibleBitmap(sourceHdc, width, height);
    /// <summary>Delete a guest-created DC without deleting its selected bitmap.</summary>
    public bool DeleteDC(ushort hdc) => Drawing.DeleteDC(hdc);
    /// <summary>Paint a rectangle with the selected brush and an explicit raster operation.</summary>
    public bool PatBlt(ushort hdc, short left, short top, short width, short height, uint operation) => Drawing.PatBlt(hdc, left, top, width, height, operation);
}
