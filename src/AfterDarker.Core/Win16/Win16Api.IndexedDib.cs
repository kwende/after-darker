using System.Buffers.Binary;
using AfterDarker.Core.Ne;
using AfterDarker.Core.Rendering;

namespace AfterDarker.Core.Win16;

public sealed partial class Win16Api
{
    /// <summary>GDI #442. Globe supplies a single BITMAPINFO and separate packed rows with CBM_INIT.</summary>
    public ushort CreateDIBitmap(ushort hdc, FarPointer16 header, uint flags, FarPointer16 bits,
        FarPointer16 info, ushort usage)
    {
        if (header != info || flags != 4 || usage != 1)
            throw new NotSupportedException($"CreateDIBitmap expects shared header, CBM_INIT and DIB_PAL_COLORS, got {flags:X8}/{usage}.");
        return Drawing.CreateBitmap(DecodeIndexedDib(hdc, info, bits));
    }

    // Each pixel indexes a WORD in the DIB table. That WORD indexes the DC's
    // logical palette. Resolve once to RGBQUADs and reuse the checked row decoder.
    private DecodedBitmap DecodeIndexedDib(ushort hdc, FarPointer16 info, FarPointer16 bits)
    {
        var palette = Drawing.CopyPaletteEntries(Drawing.PaletteSelection(hdc).Handle)
            ?? throw new InvalidOperationException("Missing selected palette.");
        var layout = DibBitmapDecoder.ReadLayout(State.Memory.Read(info, 40));
        if (layout.HeaderBytes != 40 || layout.PaletteCount == 0)
            throw new NotSupportedException("Expected an indexed BITMAPINFOHEADER.");
        byte[] table = State.Memory.Read(info, layout.HeaderBytes + 2 * layout.PaletteCount);
        byte[] expanded = new byte[layout.InfoBytes];
        table.AsSpan(0, layout.HeaderBytes).CopyTo(expanded);
        for (int i = 0; i < layout.PaletteCount; i++)
        {
            int index = BinaryPrimitives.ReadUInt16LittleEndian(table.AsSpan(layout.HeaderBytes + 2 * i));
            if (index >= palette.Length) throw new InvalidDataException($"Logical palette index {index} out of bounds.");
            var color = palette[index];
            int at = layout.HeaderBytes + 4 * i;
            expanded[at] = color.Blue;
            expanded[at + 1] = color.Green;
            expanded[at + 2] = color.Red;
        }
        return DibBitmapDecoder.Decode(layout, expanded, State.Memory.Read(bits, layout.PixelBytes));
    }
}
