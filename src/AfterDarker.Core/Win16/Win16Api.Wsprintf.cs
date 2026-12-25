using System.Globalization;
using AfterDarker.Core.Ne;

namespace AfterDarker.Core.Win16;

public sealed partial class Win16Api
{
    /// <summary>USER #420. Format ANSI literals, %% and unsigned Win16 words into a guest string.</summary>
    /// <remarks>The format controls the number of words read. Snapshot it and stage the whole output
    /// before a single checked write. See docs/win16-implementations.md#wsprintf.</remarks>
    public ushort Wsprintf(FarPointer16 destination, FarPointer16 format, Func<ushort> readWord)
    {
        Span<byte> pattern = stackalloc byte[GuestStringCapacity];
        int length = ReadGuestString(format, "wsprintf format", pattern);
        // A %u pair expands to at most five digits. Keep room for a trailing literal and NUL.
        Span<byte> output = stackalloc byte[GuestStringCapacity / 2 * 5 + 2];
        int written = 0;
        for (int i = 0; i < length; i++)
        {
            byte ch = pattern[i];
            if (ch != '%')
            {
                output[written++] = ch;
                continue;
            }
            if (++i == length) throw new NotSupportedException("Incomplete wsprintf conversion.");
            switch (pattern[i])
            {
                case (byte)'%':
                    output[written++] = (byte)'%';
                    break;
                case (byte)'u':
                    if (!readWord().TryFormat(output[written..], out int digits, provider: CultureInfo.InvariantCulture))
                        throw new InvalidOperationException("Exceeded the wsprintf output bound.");
                    written += digits;
                    break;
                default:
                    throw new NotSupportedException($"Unsupported wsprintf conversion 0x{pattern[i]:X2}.");
            }
        }
        output[written] = 0;
        State.Memory.Write(destination, output[..(written + 1)].ToArray());
        return (ushort)written;
    }
}
