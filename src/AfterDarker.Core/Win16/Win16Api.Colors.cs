using AfterDarker.Core.Ne;

namespace AfterDarker.Core.Win16;

public sealed partial class Win16Api
{
    /// <summary>Set the DC's text and monochrome-zero expansion color.</summary>
    public uint SetTextColor(ushort hdc, uint color) => Drawing.SetTextColor(hdc, color);
    /// <summary>Set the DC's background and monochrome-one expansion color.</summary>
    public uint SetBkColor(ushort hdc, uint color) => Drawing.SetBkColor(hdc, color);
    /// <summary>Set TRANSPARENT/OPAQUE background mode without changing BitBlt semantics.</summary>
    public ushort SetBkMode(ushort hdc, ushort mode) => Drawing.SetBkMode(hdc, mode);

    /// <summary>Read exactly the caller's signed byte count. No terminator is required or scanned.</summary>
    public bool TextOut(ushort hdc, short x, short y, FarPointer16 text, short count)
    {
        if (count < 0) return false;
        if (count > 256) throw new NotSupportedException("TextOut supports at most 256 bytes.");
        return Drawing.TextOut(hdc, x, y, count == 0 ? [] : State.Memory.Read(text, count));
    }
}
