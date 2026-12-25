using AfterDarker.Core.Rendering;

namespace AfterDarker.Core.Win16;

public sealed partial class Win16Drawing
{
    /// <summary>Non-owned stock bitmap returned by a memory DC's first bitmap selection.</summary>
    public const ushort DefaultBitmapHandle = 0x206;
    private const ushort FirstBitmap = 0x500, BitmapCapacity = 256;
    private const ushort FirstMemoryDc = 0x600, MemoryDcCapacity = 64;
    /// <summary>Per-guest bitmap storage ceiling, independent of the visible surface.</summary>
    public const int BitmapByteCapacity = 32 * 1024 * 1024;
    // The guest format belongs to the bitmap and survives selection into a different DC.
    internal sealed record OwnedBitmap(PixelSurface Surface, bool IsMonochrome)
    {
        internal int ByteCount => PixelSurface.BitmapStride(Surface.Width, IsMonochrome ? 1 : 24) * Surface.Height;
    }

    // The stock selection has a descriptor but no owned pixels to transfer.
    internal OwnedBitmap? FindBitmap(ushort handle) => bitmaps.GetValueOrDefault(handle);

    private readonly Dictionary<ushort, OwnedBitmap> bitmaps = [];
    /// <summary>Guest-owned bitmaps; deleting a memory DC does not destroy its bitmap.</summary>
    public int LiveBitmapCount => bitmaps.Count;
    /// <summary>Guest-created memory DCs; excludes registered host display DCs.</summary>
    public int LiveMemoryDcCount => contexts.Values.Count(context => context.IsMemory);
    /// <summary>Maximum concurrent bitmap ownership.</summary>
    public int PeakBitmapCount { get; private set; }
    /// <summary>Maximum concurrent memory DC ownership.</summary>
    public int PeakMemoryDcCount { get; private set; }
    /// <summary>RGB bytes owned by the current bitmap pool.</summary>
    public int BitmapBytes { get; private set; }

    /// <summary>Allocate an owned bitmap, copy decoded pixels and retain one-bit source-expansion semantics.</summary>
    public ushort CreateBitmap(DecodedBitmap bitmap)
    {
        if (bitmap.Width is < 1 or > 2048 || bitmap.Height is < 1 or > 2048 || bitmap.Rgb.Length != bitmap.Width * bitmap.Height * 3)
            throw new ArgumentException("Decoded bitmap dimensions and RGB storage disagree.", nameof(bitmap));
        return AllocateBitmap(bitmap.Width, bitmap.Height, bitmap.IsMonochrome, bitmap.Rgb);
    }

    // Charge the actual RGB backing store even when the guest sees a one-bit bitmap.
    private ushort AllocateBitmap(int width, int height, bool monochrome, byte[]? rgb = null)
    {
        int byteCount = width * height * 3;
        if (byteCount > BitmapByteCapacity - BitmapBytes) return 0;
        for (ushort handle = FirstBitmap; handle < FirstBitmap + BitmapCapacity; handle++)
        {
            if (bitmaps.ContainsKey(handle)) continue;
            var surface = new PixelSurface(width, height);
            if (rgb is not null) surface.LoadRgb(rgb);
            bitmaps.Add(handle, new(surface, monochrome));
            BitmapBytes += byteCount;
            PeakBitmapCount = Math.Max(PeakBitmapCount, LiveBitmapCount);
            return handle;
        }
        return 0;
    }

    /// <summary>Describe the selected host representation without disclosing its storage.</summary>
    internal byte[]? BitmapDescriptor(ushort handle)
    {
        if (!bitmaps.TryGetValue(handle, out var bitmap) && handle != DefaultBitmapHandle) return null;
        byte[] descriptor = new byte[14]; // BITMAP16, bmType and bmBits stay zero.
        int width = bitmap?.Surface.Width ?? 1, height = bitmap?.Surface.Height ?? 1;
        int depth = bitmap is { IsMonochrome: false } ? 24 : 1;
        void Word(int index, int value) =>
            System.Buffers.Binary.BinaryPrimitives.WriteInt16LittleEndian(descriptor.AsSpan(index), checked((short)value));
        Word(2, width);
        Word(4, height);
        Word(6, PixelSurface.BitmapStride(width, depth));
        descriptor[8] = 1;
        descriptor[9] = (byte)depth;
        return descriptor;
    }

    /// <summary>Detached RGB snapshot of the current target for diagnostics, including a selected memory bitmap.</summary>
    public byte[] CopyDevicePixels(ushort hdc) => RequireDeviceContext(hdc).Surface.CopyRgb();

    /// <summary>Inspect an owned bitmap after deselection without changing the guest's DC state.</summary>
    public byte[] CopyBitmapPixels(ushort handle) => bitmaps.TryGetValue(handle, out var bitmap)
        ? bitmap.Surface.CopyRgb()
        : throw new ArgumentException($"No live owned bitmap {handle:X4}.", nameof(handle));

    /// <summary>Exchange the Win16 stretch mode without touching the selected bitmap or any pixels.</summary>
    /// <remarks>BLACKONWHITE, WHITEONBLACK and COLORONCOLOR are the three Windows 3.x modes.
    /// See docs/win16-implementations.md#bitmap-stretch-mode.</remarks>
    public ushort SetStretchBltMode(ushort hdc, short mode)
    {
        if (mode is not (1 or 2 or 3) || !contexts.TryGetValue(hdc, out var context)) return 0;
        ushort previous = context.StretchBltMode;
        context.StretchBltMode = (ushort)mode;
        return previous;
    }

    /// <summary>Create a memory DC with default drawing attributes and no selected color bitmap.</summary>
    public ushort CreateCompatibleDC(ushort sourceHdc)
    {
        var display = sourceHdc == 0 ? primaryDisplay : RequireDeviceContext(sourceHdc).Display;
        for (ushort handle = FirstMemoryDc; handle < FirstMemoryDc + MemoryDcCapacity; handle++)
        {
            if (!contexts.TryAdd(handle, new(display, isMemory: true))) continue;
            PeakMemoryDcCount = Math.Max(PeakMemoryDcCount, LiveMemoryDcCount);
            return handle;
        }
        return 0; // Allocation failure is a null Win16 HDC, not a native pointer.
    }

    /// <summary>Match the display or the bitmap currently selected in a memory DC.</summary>
    /// <remarks>The stock selection is monochrome. Allocation never selects the new handle.
    /// See docs/win16-implementations.md#compatible-bitmaps for zero-fill and size limits.</remarks>
    public ushort CreateCompatibleBitmap(ushort sourceHdc, ushort width, ushort height)
    {
        return CreateBlankBitmap(width, height, RequireDeviceContext(sourceHdc).IsMonochrome);
    }

    /// <summary>Both creation APIs share the stock object, size checks and zero-filled storage.</summary>
    internal ushort CreateBlankBitmap(int width, int height, bool monochrome)
    {
        if (width < 0 || height < 0) return 0;
        if (width == 0 || height == 0) return DefaultBitmapHandle;
        if (width > 2048 || height > 2048) return 0;
        return AllocateBitmap(width, height, monochrome);
    }

    /// <summary>Release an owned DC and its selections, retaining separately owned bitmap pixels.</summary>
    public bool DeleteDC(ushort hdc) => contexts.TryGetValue(hdc, out var context) && context.IsMemory && contexts.Remove(hdc);

    private ushort SelectBitmap(Win16DeviceContext context, ushort handle)
    {
        // An owned bitmap has exactly one selected owner at a time. Default stock
        // placeholders can be selected by every memory DC. Their rendering is
        // limited to the observed black/white Rectangle subset in the DC class.
        if (!context.IsMemory || handle != DefaultBitmapHandle && contexts.Values.Any(
            other => other != context && other.SelectedBitmap == handle)) return 0;
        ushort previous = context.SelectedBitmap;
        var bitmap = handle == DefaultBitmapHandle ? null : bitmaps[handle];
        context.SelectBitmap(handle, bitmap?.Surface, bitmap?.IsMonochrome ?? true);
        return previous;
    }

    private bool DeleteBitmap(ushort handle)
    {
        if (contexts.Values.Any(context => context.SelectedBitmap == handle)) return false;
        if (!bitmaps.Remove(handle, out var bitmap)) return false;
        BitmapBytes -= bitmap.Surface.RgbByteCount;
        return true;
    }
}
