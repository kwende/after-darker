using AfterDarker.Core.Ne;
using AfterDarker.Core.Win16;

namespace AfterDarker.Runtime;

// Nested types retain the tutorial-facing API; this file describes the diagnostic snapshots.
public partial class AfterDarkSession<TState>
{
    /// <summary>Inspect a stopped import with a separately established Pascal signature, without returning.</summary>
    internal Win16CallFrame ReadFaultedPascalFrame(int argumentBytes)
    {
        RequireState(SessionState.Faulted);
        return new Win16Stack(guest, Stack, EmptyStack).ReadCallFrame(argumentBytes, "faulted import");
    }

    /// <summary>Copy checked guest bytes for postmortem comparisons before the faulted session is disposed.</summary>
    internal byte[] ReadFaultedMemory(FarPointer16 address, int count)
    {
        RequireState(SessionState.Faulted);
        return guest.Read(address, count);
    }

    /// <summary>Inspect an unfinished display or selected bitmap without publishing a playback frame.</summary>
    internal byte[] CopyFaultedDevicePixels(ushort hdc)
    {
        RequireState(SessionState.Faulted);
        RequireDrawing();
        return drawing!.CopyDevicePixels(hdc);
    }

    /// <summary>Detach an owned bitmap between guest calls or after a diagnostic stop.</summary>
    internal byte[] CopyBitmapPixels(ushort handle)
    {
        RequireState(SessionState.Initialized, SessionState.Ready, SessionState.Faulted);
        RequireDrawing();
        return drawing!.CopyBitmapPixels(handle);
    }

    /// <summary>One completed lifecycle invocation, including guest-written return value and observed globals.</summary>
    /// <param name="Name">Lifecycle label.</param>
    /// <param name="Registers">CPU state after the guest caller stored AX.</param>
    /// <param name="StoredAx">Actual guest store, checked against the returned AX register.</param>
    /// <param name="State">Module-specific global state decoded from the DLL data segment.</param>
    public sealed record PhaseResult(string Name, SegmentedGuest.CpuState Registers, ushort StoredAx,
        TState State);
    /// <summary>Detached execution evidence; obtaining this snapshot does not execute guest code.</summary>
    /// <param name="Plan">Prepared segments and relocation evidence.</param>
    /// <param name="BeforeExecution">Globals before the first guest instruction.</param>
    /// <param name="Phases">Retained lifecycle observations, bounded by diagnostic policy.</param>
    /// <param name="Calls">Retained import-call traces, bounded by diagnostic policy.</param>
    /// <param name="Interrupts">Retained software-interrupt observations.</param>
    /// <param name="Heap">Declared heap reservation, including when no LocalInit runs. LocalHeap reports current allocation state.</param>
    /// <param name="OutstandingLocks">Resident global-block locks and explicit global wires still held.</param>
    /// <param name="Instructions">Lifetime instruction count.</param>
    /// <param name="ProtectedMode">Whether CR0 still has the protection-enable bit set.</param>
    /// <param name="Diagnostics">Retention policy and complete lifetime counters.</param>
    public sealed record Result(NeLoadPlan Plan, TState BeforeExecution,
        IReadOnlyList<PhaseResult> Phases, IReadOnlyList<Win16CallTrace> Calls,
        IReadOnlyList<SegmentedGuest.InterruptVisit> Interrupts, LocalHeapReservation Heap,
        int OutstandingLocks, long Instructions, bool ProtectedMode, DiagnosticSummary Diagnostics)
    {
        /// <summary>Current live allocations and bounded capacity, detached from the running allocator.</summary>
        public LocalHeapSnapshot? LocalHeap { get; init; }
        /// <summary>Guest global allocations, separate from resident records and the local heap.</summary>
        public GlobalHeapSnapshot GlobalHeap { get; init; }
    }
    /// <summary>Distinguishes retained history length from lifetime totals.</summary>
    /// <param name="HistoryCapacity">Maximum entries per history; null means full recording.</param>
    /// <param name="TotalCalls">Lifetime import calls.</param>
    /// <param name="TotalPhases">Lifetime lifecycle calls.</param>
    /// <param name="TotalInterrupts">Lifetime software interrupts.</param>
    /// <param name="ImportCalls">Lifetime counters keyed by symbolic import identity.</param>
    public sealed record DiagnosticSummary(int? HistoryCapacity, long TotalCalls, long TotalPhases,
        long TotalInterrupts, IReadOnlyDictionary<string, long> ImportCalls);

}
