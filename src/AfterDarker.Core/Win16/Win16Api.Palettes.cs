using System.Buffers.Binary;
using AfterDarker.Core.Ne;

namespace AfterDarker.Core.Win16;

public sealed partial class Win16Api
{
    /// <summary>USER #282 selects a logical palette and returns the previous HPALETTE or zero on failure.</summary>
    public ushort SelectPalette(ushort hdc, ushort palette, bool forceBackground) =>
        Drawing.SelectPalette(hdc, palette, forceBackground);

    /// <summary>Validate the DC. A true-color display has no physical palette entries to remap.</summary>
    public ushort RealizePalette(ushort hdc)
    {
        _ = Drawing.PaletteSelection(hdc);
        return 0;
    }

    /// <summary>Copy PALETTEENTRY bytes, including flags, up to the end of this logical palette.</summary>
    public ushort GetPaletteEntries(ushort palette, ushort first, ushort count, FarPointer16 destination)
    {
        if (Drawing.CopyPaletteEntries(palette) is not { } entries || first >= entries.Length) return 0;
        int available = Math.Min(count, entries.Length - first);
        if (available == 0 || destination == default) return 0;
        byte[] result = new byte[available * 4];
        for (int i = 0; i < available; i++)
        {
            var entry = entries[first + i];
            result[4 * i] = entry.Red;
            result[4 * i + 1] = entry.Green;
            result[4 * i + 2] = entry.Blue;
            result[4 * i + 3] = entry.Flags;
        }
        State.Memory.Write(destination, result);
        return (ushort)available;
    }

    /// <summary>Decode a checked guest range before modifying the first logical entry.</summary>
    public ushort SetPaletteEntries(ushort palette, ushort first, ushort count, FarPointer16 source)
    {
        if (palette == Win16Drawing.DefaultPaletteHandle) return 0;
        int available = Math.Min(count, Drawing.PaletteSize(palette) - first);
        if (available <= 0 || source == default) return 0;
        byte[] bytes = State.Memory.Read(source, available * 4);
        Drawing.UpdatePalette(palette, first, DecodeEntries(bytes));
        return (ushort)available;
    }

    /// <summary>GDI #367 changes reserved entries and the display pixels that refer to them.</summary>
    public void AnimatePalette(ushort palette, ushort first, ushort count, FarPointer16 source)
    {
        if (palette == Win16Drawing.DefaultPaletteHandle || count == 0 || source == default ||
            first + count > Drawing.PaletteSize(palette)) return;
        var entries = DecodeEntries(State.Memory.Read(source, count * 4));
        Drawing.AnimatePalette(palette, first, entries);
    }

    /// <summary>GDI #360 copies a Win16 LOGPALETTE into an independently owned logical palette.</summary>
    /// <remarks>See docs/win16-implementations.md. Creation alone does not select or realize colors.</remarks>
    public ushort CreatePalette(FarPointer16 logicalPalette)
    {
        const int headerBytes = 4, entryBytes = 4;
        if (logicalPalette == default) return 0;
        byte[] header = State.Memory.Read(logicalPalette, headerBytes);
        ushort version = BinaryPrimitives.ReadUInt16LittleEndian(header);
        ushort count = BinaryPrimitives.ReadUInt16LittleEndian(header.AsSpan(2));
        if (version != 0x0300 || count is 0 or > 256) return 0;

        // Validate the entire range from the original offset, including the final
        // entry. Never wrap a 16-bit offset or publish a handle to a partial copy.
        byte[] bytes = State.Memory.Read(logicalPalette, headerBytes + count * entryBytes);
        return Drawing.RegisterPalette(DecodeEntries(bytes.AsSpan(headerBytes)));
    }

    private static PaletteEntry16[] DecodeEntries(ReadOnlySpan<byte> bytes)
    {
        var entries = new PaletteEntry16[bytes.Length / 4];
        for (int i = 0; i < entries.Length; i++)
        {
            int at = i * 4;
            entries[i] = new(bytes[at], bytes[at + 1], bytes[at + 2], bytes[at + 3]);
        }
        return entries;
    }
}
