using AfterDarker.Core.Ne;

namespace AfterDarker.Core.Win16;

/// <summary>Supported Win16 GlobalAlloc flags. Fixed is encoded by the absence of GMEM_MOVEABLE.</summary>
[Flags]
public enum GlobalMemoryFlags : ushort
{
    Fixed = 0,
    Movable = 0x0002,
    NoCompact = 0x0010,
    NoDiscard = 0x0020,
    ZeroInit = 0x0040,
    Share = 0x2000
}

/// <summary>Per-guest counts of successful operations and requested bytes, excluding host records.</summary>
public readonly record struct GlobalHeapSnapshot(long Allocations, long Frees, int LiveBlocks,
    int PeakBlocks, int LiveBytes, int PeakBytes, int Wires)
{
    /// <summary>Subset of Frees performed on DLL unload after WEP, separate from guest GlobalFree calls.</summary>
    public long ModuleReleases { get; init; }
    /// <summary>Requested bytes in the blocks reclaimed at module unload.</summary>
    public long ModuleBytesReleased { get; init; }
}

public sealed partial class GuestGlobalBlocks
{
    private long allocations, frees, moduleReleases, moduleBytesReleased;
    private int liveBlocks, peakBlocks, liveBytes, peakBytes, wires;

    /// <summary>Detached heap accounting. Independent of retained import history.</summary>
    public GlobalHeapSnapshot HeapSnapshot() =>
        new(allocations, frees, liveBlocks, peakBlocks, liveBytes, peakBytes, wires)
        { ModuleReleases = moduleReleases, ModuleBytesReleased = moduleBytesReleased };

    private IGuestSegmentPool Segments => memory as IGuestSegmentPool
        ?? throw new NotSupportedException("Guest memory has no data segment pool.");

    // Host policy, not a Windows handle encoding. The pool issues GDT selectors
    // with three zero low bits. Setting TI would select the absent LDT, so a
    // movable handle can never double as a usable selector in this guest.
    private const ushort MovableTag = 0x0004;
    private static ushort MovableHandle(ushort selector) => (ushort)(selector | MovableTag);

    /// <summary>One nondiscardable block owns the entire selector run, even when larger than 64 KiB.</summary>
    internal ushort Allocate(GlobalMemoryFlags flags, uint bytes, ushort callerCodeSelector)
    {
        const GlobalMemoryFlags supported =
            GlobalMemoryFlags.NoCompact | GlobalMemoryFlags.NoDiscard | GlobalMemoryFlags.ZeroInit |
            GlobalMemoryFlags.Movable | GlobalMemoryFlags.Share;
        if ((flags & ~supported) != 0)
            throw new NotSupportedException($"GlobalAlloc flags 0x{(ushort)flags:X4} require unsupported heap behavior ({bytes} bytes).");
        if (bytes is 0 or > int.MaxValue || bytes > Segments.MaximumBlockBytes) return 0;

        ushort selector = Segments.Acquire((int)bytes);
        if (selector == 0) return 0;
        if ((selector & 7) != 0)
        {
            Segments.Release(selector);
            throw new InvalidOperationException($"Expected an aligned global selector, got {selector:X4}.");
        }
        ushort handle = (flags & GlobalMemoryFlags.Movable) != 0 ? MovableHandle(selector) : selector;
        var block = new Block(new(selector, 0), (int)bytes, heapAllocation: true)
        {
            SharedOwnerCode = (flags & GlobalMemoryFlags.Share) != 0 ? callerCodeSelector : (ushort)0
        };
        if (!blocks.TryAdd(handle, block))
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

    /// <summary>Grow a movable allocation in the same selector, preserving ownership and handle identity.</summary>
    internal ushort Grow(ushort handle, uint bytes, GlobalMemoryFlags flags)
    {
        // A resize with zero flags keeps the existing block's attributes. Marbles
        // passes 0000h, Globe passes 0042h. The pool clears new bytes either way.
        if (flags != 0 && flags != (GlobalMemoryFlags.Movable | GlobalMemoryFlags.ZeroInit))
            throw new NotSupportedException($"Unsupported GlobalReAlloc flags 0x{(ushort)flags:X4}.");
        if (!blocks.TryGetValue(handle, out Block? block) || !block.HeapAllocation ||
            handle != MovableHandle(block.Address.Selector) || block.Locks != 0 ||
            bytes < block.Length || bytes > IGuestSegmentPool.SegmentBytes) return 0;
        if (bytes == block.Length) return handle;
        if (!Segments.TryGrow(block.Address.Selector, (int)bytes)) return 0;
        liveBytes += (int)bytes - block.Length;
        peakBytes = Math.Max(peakBytes, liveBytes);
        block.Length = (int)bytes;
        return handle;
    }

    // The host's far-pointer checks are segment-local. Check each slice up
    // to its exact limit without relaxing that rule for ordinary guest copies.
    private void ValidateHeapBlock(Block block)
    {
        int selector = block.Address.Selector;
        int remaining = block.Length;
        while (remaining > 0)
        {
            int length = Math.Min(remaining, IGuestSegmentPool.SegmentBytes);
            memory.ValidateWrite(new(checked((ushort)selector), 0), length);
            remaining -= length;
            selector += IGuestSegmentPool.SelectorIncrement;
        }
    }

    /// <summary>Resolve a member selector through the pool's owner and the one handle registry.</summary>
    internal ushort HandleFor(ushort selector)
    {
        if ((selector & 7) != 0 || memory is not IGuestSegmentPool pool) return 0;
        selector = pool.FirstSelectorFor(selector);
        if (selector == 0) return 0;
        if (blocks.TryGetValue(selector, out var fixedBlock) && fixedBlock.HeapAllocation) return selector;
        ushort movable = MovableHandle(selector);
        return blocks.TryGetValue(movable, out var block) && block.HeapAllocation ? movable : (ushort)0;
    }

    /// <summary>Win16 returns the original handle on failure, zero on success.</summary>
    internal ushort Free(ushort handle)
    {
        if (!blocks.TryGetValue(handle, out Block? block) || !block.HeapAllocation || block.Locks != 0)
            return handle;
        Segments.Release(block.Address.Selector);
        blocks.Remove(handle);
        frees++;
        liveBlocks--;
        liveBytes -= block.Length;
        return 0;
    }

    /// <summary>Retire only GMEM_SHARE allocations made from this DLL's code, after its WEP returns.</summary>
    /// <remarks>The saved return CS identifies the allocating image even when DS belongs to its caller.
    /// Unowned blocks and ordinary task allocations remain subject to the final leak check.
    /// See docs/win16-implementations.md#module-owned-global-memory.</remarks>
    public void ReleaseModuleBlocks(IEnumerable<ushort> codeSelectors)
    {
        var owners = codeSelectors.ToHashSet();
        var owned = blocks.Where(pair => pair.Value.SharedOwnerCode != 0 && owners.Contains(pair.Value.SharedOwnerCode))
            .ToArray();
        foreach (var (handle, block) in owned)
        {
            if (Free(handle) != 0)
                throw new InvalidOperationException($"Cannot unload module with wired global handle {handle:X4}.");
            moduleReleases++;
            moduleBytesReleased += block.Length;
        }
    }

    /// <summary>Hold a heap block at its stable guest address. There is no physical low-memory relocation.</summary>
    internal FarPointer16 Wire(ushort handle)
    {
        if (!blocks.TryGetValue(handle, out Block? block) || !block.HeapAllocation) return default;
        block.Locks = checked((ushort)(block.Locks + 1));
        wires++;
        return block.Address;
    }

    /// <summary>True only when the final explicit wire was released. An ordinary lock owns no wire.</summary>
    internal bool Unwire(ushort handle)
    {
        if (!blocks.TryGetValue(handle, out Block? block) || !block.HeapAllocation || block.Locks == 0)
            return false;
        wires--;
        return --block.Locks == 0;
    }
}
