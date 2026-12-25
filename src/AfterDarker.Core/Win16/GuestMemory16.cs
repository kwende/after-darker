using AfterDarker.Core.Ne;

namespace AfterDarker.Core.Win16;

/// <summary>Guest addresses only. Implementations must check selector, range, and write access.</summary>
public interface IGuestMemory16
{
    byte[] Read(FarPointer16 address, int count);
    void Write(FarPointer16 address, byte[] bytes);
    /// <summary>Check output storage without modifying it, before an external operation with side effects.</summary>
    /// <remarks>Memory providers must opt in to this check before hosting ScrollDC. The default fails closed.</remarks>
    void ValidateWrite(FarPointer16 address, int count) =>
        throw new NotSupportedException("This guest memory provider does not support preflight write validation.");
}

/// <summary>Optional machine capability for owned guest data. Calls occur with the CPU stopped.</summary>
public interface IGuestSegmentPool
{
    /// <summary>Win16 standard mode advances one GDT entry for each full 16-bit offset range.</summary>
    const int SegmentBytes = 1 << 16, SelectorIncrement = 8;

    /// <summary>Map a fresh zeroed block. Return its first aligned selector or zero on exhaustion.</summary>
    /// <remarks>Each subsequent 64 KiB starts at the next GDT selector (+8). Failure leaves no partial block.</remarks>
    ushort Acquire(int bytes);

    /// <summary>Largest supported request. Single-segment providers need no range support.</summary>
    int MaximumBlockBytes => SegmentBytes;

    /// <summary>Normalize a live selector to the start of its allocation for handle lookup.</summary>
    ushort FirstSelectorFor(ushort selector) => selector;

    /// <summary>Grow in place with a zeroed tail. A refusal leaves all addresses and bytes intact.</summary>
    bool TryGrow(ushort selector, int bytes) => false;

    /// <summary>Retire a whole block by the first selector returned by Acquire.</summary>
    void Release(ushort selector);
}

/// <summary>One handle namespace for resident host records, resources and guest allocations.</summary>
/// <remarks>Only the heap can retire guest allocations. See docs/win16-implementations.md.</remarks>
public sealed partial class GuestGlobalBlocks(IGuestMemory16 memory)
{
    private sealed class Block(FarPointer16 address, int length, bool heapAllocation = false)
    {
        public FarPointer16 Address { get; } = address;
        public int Length { get; set; } = length;
        public bool HeapAllocation { get; } = heapAllocation;
        // A DLL may have many code segments. Zero leaves the allocation outside DLL cleanup.
        public ushort SharedOwnerCode { get; init; }
        // Resident handles count host borrows. Nondiscardable heap objects count explicit wires only.
        public ushort Locks { get; set; }
    }
    private readonly Dictionary<ushort, Block> blocks = [];

    public void Register(ushort handle, FarPointer16 address, int length)
    {
        if (handle is 0 or ushort.MaxValue || address.Selector == 0 || length <= 0)
            throw new ArgumentException("Resident block needs a non-null handle, selector, and positive size.");
        _ = memory.Read(address, length); // Ensure backing memory exists before publishing its handle.
        blocks.Add(handle, new(address, length));
    }

    /// <summary>Guest-visible bytes in the entire allocation, excluding any page padding or adjacent blocks.</summary>
    internal uint Size(ushort handle) => blocks.TryGetValue(handle, out var block) ? (uint)block.Length : 0;

    public FarPointer16 Lock(ushort handle)
    {
        Block block = Find(handle);
        // In protected mode a selector survives relocation. GlobalLock on a
        // nondiscardable heap block takes no counted lock, even when movable
        // (Microsoft Q61285). DGROUP and discardable objects are separate cases.
        if (block.HeapAllocation)
            ValidateHeapBlock(block);
        else
        {
            _ = memory.Read(block.Address, block.Length);
            block.Locks = checked((ushort)(block.Locks + 1));
        }
        return block.Address;
    }

    // Only a resident borrow changes here. Explicit wires require GlobalUnWire.
    public ushort Unlock(ushort handle)
    {
        Block block = Find(handle);
        if (block.HeapAllocation) return 0;
        if (block.Locks == 0) throw new InvalidOperationException($"Unbalanced GlobalUnlock({handle:X4}).");
        return --block.Locks;
    }

    /// <summary>Release the registration only after the final unlock.</summary>
    internal bool Unregister(ushort handle) =>
        Find(handle) is { HeapAllocation: false, Locks: 0 } && blocks.Remove(handle);

    public int OutstandingLocks => blocks.Values.Sum(b => b.Locks);
    /// <summary>Host records and resource borrows must always balance by the end of a lifecycle call.</summary>
    public int ResidentLocks => blocks.Values.Where(b => !b.HeapAllocation).Sum(b => b.Locks);
    private Block Find(ushort handle) => blocks.TryGetValue(handle, out Block? block) ? block
        : throw new InvalidOperationException($"Unknown global handle {handle:X4}; no guest pointer returned.");
}
