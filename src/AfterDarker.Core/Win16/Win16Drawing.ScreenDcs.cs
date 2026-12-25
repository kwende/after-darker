namespace AfterDarker.Core.Win16;

public sealed partial class Win16Drawing
{
    // The Win16 SDK describes five common display contexts. Reserve a distinct
    // range between the palette and region pools, already excluded by Register.
    private const ushort FirstScreenDc = FirstPalette + PaletteCapacity, ScreenDcCapacity = 5;
    private static bool IsScreenDc(ushort handle) =>
        handle >= FirstScreenDc && handle < FirstScreenDc + ScreenDcCapacity;

    /// <summary>Outstanding GetDC calls, excluding permanent display and memory DCs.</summary>
    public int LiveScreenDcCount => contexts.Keys.Count(IsScreenDc);
    /// <summary>Maximum simultaneous screen DCs borrowed by this guest.</summary>
    public int PeakScreenDcCount { get; private set; }

    /// <summary>Give the caller fresh drawing attributes over the primary guest display.</summary>
    /// <remarks>Only the screen exists in this guest. No native window or DC is involved.</remarks>
    public ushort GetDC(ushort hwnd)
    {
        if (hwnd != 0 || primaryDisplay is null) return 0;
        for (ushort handle = FirstScreenDc; handle < FirstScreenDc + ScreenDcCapacity; handle++)
        {
            if (contexts.ContainsKey(handle)) continue;
            contexts.Add(handle, new(primaryDisplay));
            PeakScreenDcCount = Math.Max(PeakScreenDcCount, LiveScreenDcCount);
            return handle;
        }
        return 0;
    }

    /// <summary>Drop only the matching screen DC and its selections. The display and objects survive.</summary>
    public bool ReleaseDC(ushort hwnd, ushort hdc) =>
        hwnd == 0 && IsScreenDc(hdc) && contexts.Remove(hdc);
}
