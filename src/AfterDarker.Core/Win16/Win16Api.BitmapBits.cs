using AfterDarker.Core.Ne;

namespace AfterDarker.Core.Win16;

public sealed partial class Win16Api
{
    /// <summary>GDI #74. Export a byte prefix in the device format advertised by GetObject.</summary>
    public uint GetBitmapBits(ushort handle, int count, FarPointer16 destination)
    {
        if (Drawing.FindBitmap(handle) is not { } bitmap) return 0;
        if (destination == default) return (uint)bitmap.ByteCount;
        if (destination.Selector == 0 || count <= 0) return 0;
        int length = Math.Min(count, bitmap.ByteCount);
        CheckBitmapRange(destination, length);
        State.Memory.Write(destination, bitmap.Surface.ExportBitmapBits(bitmap.IsMonochrome, length));
        return (uint)length;
    }

    /// <summary>GDI #106. Read the complete guest range before changing even the first pixel.</summary>
    public uint SetBitmapBits(ushort handle, uint count, FarPointer16 source)
    {
        if (source.Selector == 0 || count == 0 || Drawing.FindBitmap(handle) is not { } bitmap) return 0;
        int length = (int)Math.Min(count, (uint)bitmap.ByteCount);
        CheckBitmapRange(source, length);
        bitmap.Surface.ImportBitmapBits(bitmap.IsMonochrome, State.Memory.Read(source, length));
        return (uint)length;
    }

    private static void CheckBitmapRange(FarPointer16 pointer, int length)
    {
        if (pointer.Offset + length > IGuestSegmentPool.SegmentBytes)
            throw new NotSupportedException($"Bitmap bits at {pointer} ({length} bytes) cross a guest segment boundary.");
    }
}
