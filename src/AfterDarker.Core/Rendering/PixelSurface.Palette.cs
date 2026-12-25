using AfterDarker.Core.Win16;

namespace AfterDarker.Core.Rendering;

public sealed partial class PixelSurface
{
    // Only a display painted with reserved indices needs this plane. Zero is
    // ordinary RGB. The upper word identifies the palette, the low word the
    // index. No RGB value is sacrificed to represent a palette reference.
    private uint[]? palettePixels;
    private ReadOnlyMemory<PaletteEntry16> activeEntries;
    private ushort activePalette;

    /// <summary>Bind the drawing DC's palette only while the synchronous operation runs.</summary>
    internal T WithDrawingState<T>(RasterClipRegion? clip, ReadOnlyMemory<PaletteEntry16> entries,
        ushort palette, Func<PixelSurface, T> operation)
    {
        var previous = (activeEntries, activePalette);
        (activeEntries, activePalette) = (entries, palette);
        try { return WithClip(clip, operation); }
        finally { (activeEntries, activePalette) = previous; }
    }

    private uint ResolvePaint(int pixel, uint source, RasterMix mix)
    {
        uint reference = 0;
        if (source >> 24 == 1)
        {
            int index = (ushort)source;
            if (index >= activeEntries.Length)
                throw new NotSupportedException($"Palette index {index} outside the selected {activeEntries.Length} entries.");
            var entry = activeEntries.Span[index];
            source = entry.Rgb;
            if (activePalette != 0 && entry.Reserved && mix == RasterMix.CopyPen)
            {
                palettePixels ??= new uint[Width * Height];
                reference = ((uint)activePalette << 16) | (uint)index;
            }
        }
        if (palettePixels is not null) palettePixels[pixel] = reference;
        return source;
    }

    /// <summary>Change only retained pixels in the animated range. No geometry is replayed.</summary>
    internal void RefreshPalette(ushort palette, ReadOnlySpan<PaletteEntry16> entries, int first, int count)
    {
        if (palettePixels is null) return;
        uint start = ((uint)palette << 16) | (uint)first;
        bool changed = false;
        for (int i = 0; i < palettePixels.Length; i++)
        {
            uint reference = palettePixels[i];
            if (reference < start || reference >= start + count) continue;
            var entry = entries[(ushort)reference];
            int offset = i * 3;
            if (pixels[offset] == entry.Red && pixels[offset + 1] == entry.Green && pixels[offset + 2] == entry.Blue)
                continue;
            pixels[offset] = entry.Red;
            pixels[offset + 1] = entry.Green;
            pixels[offset + 2] = entry.Blue;
            changed = true;
        }
        if (changed && Revision < long.MaxValue) Revision++;
    }

    internal void DetachPalette(ushort palette)
    {
        if (palettePixels is null) return;
        for (int i = 0; i < palettePixels.Length; i++)
            if (palettePixels[i] >> 16 == palette) palettePixels[i] = 0;
    }
}
