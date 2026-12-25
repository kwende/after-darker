using AfterDarker.Core.Rendering;

namespace AfterDarker.Core.Win16;

public sealed partial class Win16Drawing
{
    /// <summary>Return the previous flags, or the Win16 error word without mutating the DC.</summary>
    public ushort SetTextAlign(ushort hdc, ushort flags)
    {
        var alignment = new TextAlignment16(flags);
        if (!alignment.IsValid || !contexts.TryGetValue(hdc, out var context)) return ushort.MaxValue;
        ushort previous = context.TextAlignment.Flags;
        context.TextAlignment = alignment;
        return previous;
    }

    /// <summary>Measure fixed cells in logical units, independent of origin, alignment and clip.</summary>
    internal uint GetTextExtent(ushort hdc, ReadOnlySpan<byte> text)
    {
        _ = RequireDeviceContext(hdc);
        return ((uint)StatusFont.Height << 16) | (uint)StatusFont.Width(text.Length);
    }

    /// <summary>Align the complete run first. Commit any current-position change only after successful output.</summary>
    internal bool TextOut(ushort hdc, short x, short y, byte[] text)
    {
        var context = RequireDeviceContext(hdc);
        if (text.Length == 0) return true;
        var alignment = context.TextAlignment;
        if (alignment.UseCurrentPosition) (x, y) = (context.CurrentX, context.CurrentY);
        int width = StatusFont.Width(text.Length);
        var (left, top) = alignment.TopLeft(x, y, width);
        int changed = context.Draw(surface => surface.TextOut(left, top, text, context.TextColor,
            context.BackgroundColor, context.BackgroundMode == 2, context.WindowOrigin));
        if (alignment.UseCurrentPosition)
            context.CurrentX = unchecked((short)(x + alignment.Advance(width)));

        // Only the diagnostic RECT16 needs saturation. Raster arithmetic uses full integers.
        static short Bound(int value) => (short)Math.Clamp(value, short.MinValue, short.MaxValue);
        RecordOperation("TextOut", hdc, new(Bound(left), Bound(top), Bound(left + width),
            Bound(top + StatusFont.Height)), changed);
        return true;
    }

    /// <summary>Set text/monochrome-zero color and return the previous COLORREF.</summary>
    public uint SetTextColor(ushort hdc, uint color)
    {
        uint resolved = Win16Color.ResolveSolidRgb(color);
        Win16DeviceContext context = RequireDeviceContext(hdc);
        uint previous = context.TextColor;
        context.TextColor = resolved;
        return previous;
    }
    /// <summary>Set background/monochrome-one color and return the previous COLORREF.</summary>
    public uint SetBkColor(ushort hdc, uint color)
    {
        uint resolved = Win16Color.ResolveSolidRgb(color);
        Win16DeviceContext context = RequireDeviceContext(hdc);
        uint previous = context.BackgroundColor;
        context.BackgroundColor = resolved;
        return previous;
    }
    /// <summary>Store TRANSPARENT (1) or OPAQUE (2); invalid values return zero without mutation.</summary>
    /// <remarks>Background mode applies to TextOut. It does not make BitBlt transparent.</remarks>
    public ushort SetBkMode(ushort hdc, ushort mode)
    {
        Win16DeviceContext context = RequireDeviceContext(hdc);
        if (mode is not (1 or 2)) return 0;
        ushort previous = context.BackgroundMode;
        context.BackgroundMode = mode;
        return previous;
    }
}
