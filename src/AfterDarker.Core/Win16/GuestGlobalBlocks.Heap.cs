using AfterDarker.Core.Ne;

namespace AfterDarker.Core.Win16;

/// <summary>Supported Win16 GlobalAlloc flags. Fixed is encoded by the absence of GMEM_MOVEABLE.</summary>
[Flags]
public enum GlobalMemoryFlags : ushort
{
    Fixed = 0,
    NoCompact = 0x0010,
    NoDiscard = 0x0020,
    ZeroInit = 0x0040
}

/// <summary>Per-guest counts of successful operations and requested bytes, excluding host records.</summary>
public readonly record struct GlobalHeapSnapshot(long Allocations, long Frees, int LiveBlocks,
    int PeakBlocks, int LiveBytes, int PeakBytes, int Wires);

public sealed partial class GuestGlobalBlocks
{
    private long allocations, frees;
    private int liveBlocks, peakBlocks, liveBytes, peakBytes, wires;

    /// <summary>Detached heap accounting. Independent of retained import history.</summary>
    public GlobalHeapSnapshot HeapSnapshot() =>
        new(allocations, frees, liveBlocks, peakBlocks, liveBytes, peakBytes, wires);

    private IGuestSegmentPool Segments => memory as IGuestSegmentPool
        ?? throw new NotSupportedException("Guest memory has no data segment pool.");

    /// <summary>Allocate one fixed, nondiscardable segment. No compaction or discard is performed.</summary>
    internal ushort Allocate(GlobalMemoryFlags flags, uint bytes)
    {
        const GlobalMemoryFlags supported =
            GlobalMemoryFlags.NoCompact | GlobalMemoryFlags.NoDiscard | GlobalMemoryFlags.ZeroInit;
        if ((flags & ~supported) != 0)
            throw new NotSupportedException($"GlobalAlloc flags 0x{(ushort)flags:X4} require unsupported heap behavior.");
        if (bytes is 0 or > 65536) return 0;

        ushort selector = Segments.Acquire((int)bytes);
        if (selector == 0) return 0;
        // Fixed handles identify the segment itself. Keep that policy here,
        // independent of selector allocation and ordinary host handle lookup.
        ushort handle = selector;
        if (!blocks.TryAdd(handle, new(new(selector, 0), (int)bytes, fixedAllocation: true)))
        {
            Segments.Release(selector);
            throw new InvalidOperationException($"GlobalAlloc handle {handle:X4} collides with a registered block.");
        }

        allocations++;
        liveBlocks++;
        peakBlocks = Math.Max(peakBlocks, liveBlocks);
        liveBytes += (int)bytes;
        peakBytes = Math.Max(peakBytes, liveBytes);
        return handle;
    }

    /// <summary>Win16 returns the original handle on failure, zero on success.</summary>
    internal ushort Free(ushort handle)
    {
        if (!blocks.TryGetValue(handle, out Block? block) || !block.FixedAllocation || block.Locks != 0)
            return handle;
        Segments.Release(block.Address.Selector);
        blocks.Remove(handle);
        frees++;
        liveBlocks--;
        liveBytes -= block.Length;
        return 0;
    }

    /// <summary>Hold a fixed block at its stable guest address. There is no physical low-memory relocation.</summary>
    internal FarPointer16 Wire(ushort handle)
    {
        if (!blocks.TryGetValue(handle, out Block? block) || !block.FixedAllocation) return default;
        block.Locks = checked((ushort)(block.Locks + 1));
        wires++;
        return block.Address;
    }

    /// <summary>True only when the final explicit wire was released. An ordinary fixed lock owns no wire.</summary>
    internal bool Unwire(ushort handle)
    {
        if (!blocks.TryGetValue(handle, out Block? block) || !block.FixedAllocation || block.Locks == 0)
            return false;
        wires--;
        return --block.Locks == 0;
    }
}
