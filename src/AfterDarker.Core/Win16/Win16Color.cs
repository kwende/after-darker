namespace AfterDarker.Core.Win16;

/// <summary>Resolve supported COLORREF encodings for our true-color software device.</summary>
/// <remarks>PALETTERGB supplies RGB directly. Pens and brushes may instead carry a
/// PALETTEINDEX until drawing on a DC. See docs/research/vertigo.md.</remarks>
internal static class Win16Color
{
    private const uint RgbEncoding = 0, PaletteRelativeRgbEncoding = 2;
    private const uint RgbComponentMask = 0x00FFFFFF;
    /// <summary>Keep a validated index in the original COLORREF encoding until the object is used.</summary>
    public static uint PenOrBrush(uint color) =>
        color is >= 0x01000000 and <= 0x010000FF ? color : ResolveSolidRgb(color);

    /// <summary>Return 0x00BBGGRR, rejecting encodings that need unsupported palette state.</summary>
    public static uint ResolveSolidRgb(uint color)
    {
        uint encoding = color >> 24;
        if (encoding is not (RgbEncoding or PaletteRelativeRgbEncoding))
            throw new NotSupportedException("This operation requires RGB or PALETTERGB.");
        return color & RgbComponentMask;
    }
}
