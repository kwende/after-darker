namespace AfterDarker.Core.Win16;

/// <summary>PC BIOS INT 1Ah, AH=00h. One read-to-clear midnight flag per guest.</summary>
/// <remarks>See docs/research/ad-rsrc-investigation.md for the observed startup call.</remarks>
public sealed class BiosClock
{
    public const int InterruptNumber = 0x1A;
    public const byte GetSystemTime = 0x00;
    public const int TicksPerDay = 0x1800B0;
    private DateOnly? lastRead;

    /// <summary>Return AL and CX:DX. The first reading establishes the day without reporting a past rollover.</summary>
    public (byte Midnight, uint Ticks) Read(DateTime time)
    {
        DateOnly day = DateOnly.FromDateTime(time);
        bool midnight = lastRead is DateOnly previous && day > previous;
        lastRead = day;
        // Scale before truncating. Even the final 100 ns before midnight must
        // still be in the last BIOS tick, never one tick into the next day.
        long ticks = time.TimeOfDay.Ticks * TicksPerDay / TimeSpan.TicksPerDay;
        return (midnight ? (byte)1 : (byte)0, (uint)ticks);
    }
}
