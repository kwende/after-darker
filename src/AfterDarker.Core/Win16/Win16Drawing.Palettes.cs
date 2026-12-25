namespace AfterDarker.Core.Win16;

/// <summary>Win16 PALETTEENTRY in byte order. The fourth byte holds flags, not alpha.</summary>
public readonly record struct PaletteEntry16(byte Red, byte Green, byte Blue, byte Flags)
{
    internal uint Rgb => (uint)(Red | Green << 8 | Blue << 16);
    internal bool Reserved => (Flags & 1) != 0; // PC_RESERVED
}

public sealed partial class Win16Drawing
{
    /// <summary>Win16 DEFAULT_PALETTE stock index.</summary>
    public const short DefaultPaletteIndex = 15;
    /// <summary>Permanent palette identity, outside the guest-owned palette pool.</summary>
    public const ushort DefaultPaletteHandle = 0x208;

    // Use the already reserved gap between memory DCs (0600h–063Fh) and regions (0700h).
    private const ushort FirstPalette = FirstMemoryDc + MemoryDcCapacity, PaletteCapacity = 64;
    private readonly Dictionary<ushort, PaletteEntry16[]> palettes = [];

    // The 20 fixed entries observed via GetPaletteEntries(DEFAULT_PALETTE).
    // Stock entries are readable, never charged against guest ownership or mutated.
    private static readonly PaletteEntry16[] StockPalette =
    [
        new(0, 0, 0, 0), new(128, 0, 0, 0), new(0, 128, 0, 0), new(128, 128, 0, 0),
        new(0, 0, 128, 0), new(128, 0, 128, 0), new(0, 128, 128, 0), new(192, 192, 192, 0),
        new(192, 220, 192, 0), new(166, 202, 240, 0), new(255, 251, 240, 0), new(160, 160, 164, 0),
        new(128, 128, 128, 0), new(255, 0, 0, 0), new(0, 255, 0, 0), new(255, 255, 0, 0),
        new(0, 0, 255, 0), new(255, 0, 255, 0), new(0, 255, 255, 0), new(255, 255, 255, 0)
    ];

    internal static ReadOnlyMemory<PaletteEntry16> DefaultEntries => StockPalette;

    private PaletteEntry16[]? PaletteEntries(ushort handle) =>
        handle == DefaultPaletteHandle ? StockPalette : palettes.GetValueOrDefault(handle);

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
        context.PaletteEntries = PaletteEntries(palette)!;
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

    internal int PaletteSize(ushort handle) => PaletteEntries(handle)?.Length ?? 0;

    /// <summary>Replace entries on the existing logical object. All selecting DCs share the same handle.</summary>
    internal void UpdatePalette(ushort handle, int first, ReadOnlySpan<PaletteEntry16> entries) =>
        entries.CopyTo(palettes[handle].AsSpan(first));

    // The original restores the stock palette after every draw. Painted indices
    // still belong to the palette that produced them, even while deselected.
    internal void AnimatePalette(ushort handle, int first, ReadOnlySpan<PaletteEntry16> entries)
    {
        var palette = palettes[handle];
        for (int i = 0; i < entries.Length; i++)
        {
            ref var old = ref palette[first + i];
            if (old.Reserved) old = entries[i] with { Flags = old.Flags };
        }
        foreach (var dc in contexts.Values)
            if (!dc.IsMemory) dc.Surface.RefreshPalette(handle, palette, first, entries.Length);
    }

    private bool DeletePalette(ushort handle)
    {
        if (contexts.Values.Any(dc => dc.Palette.Handle == handle)) return false;
        // Freeze the last RGB values before the guest can reuse this handle.
        foreach (var dc in contexts.Values)
            if (!dc.IsMemory) dc.Surface.DetachPalette(handle);
        return palettes.Remove(handle);
    }

    /// <summary>Detached diagnostic snapshot, or null for an unknown or retired palette.</summary>
    public PaletteEntry16[]? CopyPaletteEntries(ushort handle) =>
        PaletteEntries(handle)?.ToArray();
}
