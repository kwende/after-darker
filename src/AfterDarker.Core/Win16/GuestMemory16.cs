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

/// <summary>Optional machine capability for an owned data segment. Calls occur with the CPU stopped.</summary>
public interface IGuestSegmentPool
{
    /// <summary>Map a fresh zeroed segment of 1..65536 bytes. Return selector zero on pool exhaustion.</summary>
    ushort Acquire(int bytes);

    /// <summary>Retire only a live segment returned by Acquire, including its backing pages.</summary>
    void Release(ushort selector);
}

/// <summary>One handle namespace for resident host records, resources and guest allocations.</summary>
/// <remarks>Only the heap can retire guest allocations. See docs/win16-implementations.md.</remarks>
public sealed partial class GuestGlobalBlocks(IGuestMemory16 memory)
{
    private sealed class Block(FarPointer16 address, int length, bool fixedAllocation = false)
    {
        public FarPointer16 Address { get; } = address;
        public int Length { get; } = length;
        public bool FixedAllocation { get; } = fixedAllocation;
        // Resident handles count host borrows. Fixed heap objects count explicit wires only.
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

    public FarPointer16 Lock(ushort handle)
    {
        Block block = Find(handle);
        // Protected-mode GlobalLock on ordinary fixed memory returns a pointer
        // without taking a movable/discardable lock (Microsoft Q61285).
        if (block.FixedAllocation)
            memory.ValidateWrite(block.Address, block.Length);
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
        if (block.FixedAllocation) return 0;
        if (block.Locks == 0) throw new InvalidOperationException($"Unbalanced GlobalUnlock({handle:X4}).");
        return --block.Locks;
    }

    /// <summary>Release the registration only after the final unlock.</summary>
    internal bool Unregister(ushort handle) =>
        Find(handle) is { FixedAllocation: false, Locks: 0 } && blocks.Remove(handle);

    public int OutstandingLocks => blocks.Values.Sum(b => b.Locks);
    /// <summary>Host records and resource borrows must always balance by the end of a lifecycle call.</summary>
    public int ResidentLocks => blocks.Values.Where(b => !b.FixedAllocation).Sum(b => b.Locks);
    private Block Find(ushort handle) => blocks.TryGetValue(handle, out Block? block) ? block
        : throw new InvalidOperationException($"Unknown global handle {handle:X4}; no guest pointer returned.");
}
