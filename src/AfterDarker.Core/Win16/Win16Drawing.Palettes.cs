namespace AfterDarker.Core.Win16;

/// <summary>Win16 PALETTEENTRY in byte order. The fourth byte holds flags, not alpha.</summary>
public readonly record struct PaletteEntry16(byte Red, byte Green, byte Blue, byte Flags);

public sealed partial class Win16Drawing
{
    /// <summary>Win16 DEFAULT_PALETTE stock index.</summary>
    public const short DefaultPaletteIndex = 15;
    /// <summary>Permanent palette identity, outside the guest-owned palette pool.</summary>
    public const ushort DefaultPaletteHandle = 0x208;

    // Use the already reserved gap between memory DCs (0600h–063Fh) and regions (0700h).
    private const ushort FirstPalette = FirstMemoryDc + MemoryDcCapacity, PaletteCapacity = 64;
    private readonly Dictionary<ushort, PaletteEntry16[]> palettes = [];

    /// <summary>Logical palettes owned by this guest, independent of any HDC.</summary>
    public int LivePaletteCount => palettes.Count;
    /// <summary>High-water mark of simultaneous guest palette ownership.</summary>
    public int PeakPaletteCount { get; private set; }

    /// <summary>Inspect the selected logical palette and background request without changing either.</summary>
    public (ushort Handle, bool ForceBackground) PaletteSelection(ushort hdc) => RequireDeviceContext(hdc).Palette;

    /// <summary>Exchange palette selections on one DC. The guest's 24-bit surface is unchanged.</summary>
    public ushort SelectPalette(ushort hdc, ushort palette, bool forceBackground)
    {
        if (!contexts.TryGetValue(hdc, out var context)) return 0;
        if (palette != DefaultPaletteHandle)
        {
            if (!palettes.ContainsKey(palette)) return 0;
            // Several DCs may share one logical palette on the same display.
            if (contexts.Values.Any(dc => dc.Palette.Handle == palette && dc.Display != context.Display)) return 0;
        }
        ushort previous = context.Palette.Handle;
        context.Palette = (palette, forceBackground);
        return previous;
    }

    /// <summary>Take ownership of the API's decoded copy. Return NULL if the pool is full.</summary>
    internal ushort RegisterPalette(PaletteEntry16[] entries)
    {
        for (ushort handle = FirstPalette; handle < FirstPalette + PaletteCapacity; handle++)
        {
            if (!palettes.TryAdd(handle, entries)) continue;
            PeakPaletteCount = Math.Max(PeakPaletteCount, palettes.Count);
            return handle;
        }
        return 0;
    }

    /// <summary>Detached diagnostic snapshot, or null for an unknown or retired palette.</summary>
    public PaletteEntry16[]? CopyPaletteEntries(ushort handle) =>
        palettes.TryGetValue(handle, out var entries) ? entries.ToArray() : null;
}
