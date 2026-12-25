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

    /// <summary>GDI #346 exchanges the alignment flags for one DC and returns the old word.</summary>
    public ushort SetTextAlign(ushort hdc, ushort flags) => Drawing.SetTextAlign(hdc, flags);

    /// <summary>GDI #91 measures exactly count bytes, returning height in DX and width in AX.</summary>
    public uint GetTextExtent(ushort hdc, FarPointer16 text, short count)
    {
        if (count <= 0) return 0;
        return Drawing.GetTextExtent(hdc, ReadText(text, count, nameof(GetTextExtent)));
    }

    /// <summary>Read exactly the caller's signed byte count. No terminator is required or scanned.</summary>
    public bool TextOut(ushort hdc, short x, short y, FarPointer16 text, short count)
    {
        if (count < 0) return false;
        return Drawing.TextOut(hdc, x, y, ReadText(text, count, nameof(TextOut)));
    }

    private byte[] ReadText(FarPointer16 text, short count, string function)
    {
        if (count > 256) throw new NotSupportedException($"{function} supports at most 256 bytes.");
        return count == 0 ? [] : State.Memory.Read(text, count);
    }
}
