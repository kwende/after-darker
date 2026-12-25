using System.Buffers.Binary;
using AfterDarker.Core.Ne;

namespace AfterDarker.Core.Win16;

public sealed partial class Win16Api
{
    /// <summary>USER #282 selects a logical palette and returns the previous HPALETTE or zero on failure.</summary>
    public ushort SelectPalette(ushort hdc, ushort palette, bool forceBackground) =>
        Drawing.SelectPalette(hdc, palette, forceBackground);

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
        var entries = new PaletteEntry16[count];
        for (int i = 0; i < count; i++)
        {
            int at = headerBytes + i * entryBytes;
            entries[i] = new(bytes[at], bytes[at + 1], bytes[at + 2], bytes[at + 3]);
        }
        return Drawing.RegisterPalette(entries);
    }
}
