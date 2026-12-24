using AfterDarker.Core.Rendering;

namespace AfterDarker.Core.Win16;

public sealed partial class Win16Drawing
{
    /// <summary>Default left/top alignment without updating the current position.</summary>
    internal bool TextOut(ushort hdc, short x, short y, byte[] text)
    {
        var context = RequireDeviceContext(hdc);
        if (text.Length == 0) return true;
        int changed = context.Draw(surface => surface.TextOut(x, y, text, context.TextColor,
            context.BackgroundColor, context.BackgroundMode == 2, context.WindowOrigin));
        // Only the diagnostic RECT16 needs saturation. Raster arithmetic uses full integers.
        short right = (short)Math.Min(short.MaxValue, x + StatusFont.Advance * text.Length);
        short bottom = (short)Math.Min(short.MaxValue, y + StatusFont.Height);
        RecordOperation("TextOut", hdc, new(x, y, right, bottom), changed);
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
