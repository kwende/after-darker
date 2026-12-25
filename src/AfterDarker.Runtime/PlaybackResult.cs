using AfterDarker.Core.Win16;

namespace AfterDarker.Runtime;

/// <summary>Evidence from one completed lifecycle call.</summary>
/// <param name="Name">Lifecycle name such as INITIALIZE, DRAWFRAME, or WEP.</param>
/// <param name="StoredAx">Result written to memory by our guest caller after the DLL returned.</param>
/// <param name="Registers">CPU snapshot at the end of that caller.</param>
public sealed record PlaybackPhase(string Name, ushort StoredAx, SegmentedGuest.CpuState Registers);

/// <summary>Module-independent playback diagnostics suitable for a host or test assertion.</summary>
/// <param name="ModuleName">Verified module identity.</param>
/// <param name="Phases">Retained recent lifecycle calls, not necessarily every call.</param>
/// <param name="Instructions">Lifetime instruction total, saturating at long.MaxValue.</param>
/// <param name="OutstandingLocks">Resident global-block locks still held by the guest.</param>
/// <param name="RetainedCalls">Number of import traces retained under the diagnostic policy.</param>
/// <param name="LivePens">Owned pens still allocated, excluding stock objects.</param>
/// <param name="PeakPens">Maximum simultaneous owned pens during this session.</param>
/// <param name="ImportCalls">Lifetime call counts keyed by symbolic import name.</param>
public sealed record PlaybackResult(string ModuleName, IReadOnlyList<PlaybackPhase> Phases, long Instructions,
    int OutstandingLocks, int RetainedCalls, int LivePens, int PeakPens, IReadOnlyDictionary<string, long> ImportCalls)
{
    /// <summary>DLLs export WEP. The embedded Starry Night dispatcher has CLOSE only.</summary>
    public bool RequiresWep { get; init; } = true;
    /// <summary>Earlier guests closed for RESTART_ME. Resource and phase snapshots describe the final guest.</summary>
    public long CompletedRestarts { get; init; }

    /// <summary>Guest library names in startup order. Their WEP calls must follow the root's in reverse.</summary>
    public IReadOnlyList<string> GuestLibraries { get; init; } = [];

    /// <summary>Verify the actual final call sequence without inventing an EXE exit code.</summary>
    public bool HasShutdownEvidence
    {
        get
        {
            int end = Phases.Count;
            foreach (var name in GuestLibraries)
            {
                if (end == 0 || Phases[--end] is not { StoredAx: 1 } phase || phase.Name != $"{name} WEP")
                    return false;
            }
            if (RequiresWep && (end == 0 || Phases[--end] is not { Name: "WEP", StoredAx: 1 })) return false;
            return end > 0 && Phases[end - 1].Name == "CLOSE";
        }
    }

    /// <summary>Owned clipping-region handles remaining; copied DC clips are excluded.</summary>
    public int LiveRegions { get; init; }
    /// <summary>Maximum simultaneous owned clipping regions.</summary>
    public int PeakRegions { get; init; }
    /// <summary>Guest-owned logical palettes remaining, zero after successful shutdown.</summary>
    public int LivePalettes { get; init; }
    /// <summary>Maximum simultaneous logical palettes in this guest.</summary>
    public int PeakPalettes { get; init; }
    /// <summary>Owned brushes remaining; zero after successful guest shutdown.</summary>
    public int LiveBrushes { get; init; }
    /// <summary>Maximum simultaneous owned brushes, excluding stock objects.</summary>
    public int PeakBrushes { get; init; }
    /// <summary>Guest bitmap objects remaining, excluding default stock placeholders.</summary>
    public int LiveBitmaps { get; init; }
    /// <summary>Largest number of simultaneously owned bitmaps.</summary>
    public int PeakBitmaps { get; init; }
    /// <summary>Guest-created memory DCs remaining; host display contexts are excluded.</summary>
    public int LiveMemoryDcs { get; init; }
    /// <summary>Largest number of simultaneously owned memory DCs.</summary>
    public int PeakMemoryDcs { get; init; }
    /// <summary>Common screen DCs still borrowed through GetDC, zero after successful shutdown.</summary>
    public int LiveScreenDcs { get; init; }
    /// <summary>Maximum simultaneous GetDC borrows in this guest.</summary>
    public int PeakScreenDcs { get; init; }
    /// <summary>Bytes currently owned by guest bitmap storage.</summary>
    public int BitmapBytes { get; init; }
    /// <summary>Detached local-heap ownership, including remaining allocations and locks at shutdown.</summary>
    public LocalHeapSnapshot? LocalHeap { get; init; }
    /// <summary>Per-session global allocation counters, excluding host registrations.</summary>
    public GlobalHeapSnapshot GlobalHeap { get; init; }
    /// <summary>Reached image checkpoints inside DRAWFRAME; zero for profiles that present only after return.</summary>
    public long IntermediateFrames { get; init; }
}
