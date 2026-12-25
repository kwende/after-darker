using AfterDarker.Core.Win16;
using AfterDarker.Core.X86;
using UnicornEngine.Const;

namespace AfterDarker.Runtime;

/// <summary>Bounded data segments for host services invoked between CPU slices.</summary>
/// <remarks>GDTR never changes after Install. Each selector always uses the same 64 KiB range.
/// Only live pages are mapped. See docs/runtime-code-map.md.</remarks>
public sealed partial class SegmentedGuest
{
    internal const int DataSlotCount = 2048;
    internal const int DataByteBudget = 16 * 1024 * 1024;
    private const int SegmentBytes = IGuestSegmentPool.SegmentBytes;
    private const uint DataArenaBase = 0x01000000;
    private const uint DataArenaEnd = DataArenaBase + DataSlotCount * SegmentBytes;
    private const int FirstDataSelector = (MaximumSegments + 1) * DescriptorBytes;
    private static readonly byte[] ZeroSegment = new byte[SegmentBytes];
    private readonly DataBlock?[] slotOwners = new DataBlock?[DataSlotCount];
    private int mappedDataBytes;

    // A released single-page block has no descriptor, owner or valid bytes.
    // Keep only its backing page for reuse at the same address. Host and CPU
    // accesses still require an active region. Every new allocation is cleared.
    private readonly HashSet<int> idlePages = [];
    internal bool ReuseSmallBlockPages { get; init; }
    internal int DataSlotLimit { get; init; } = DataSlotCount;
    internal int IdlePageCount => idlePages.Count;

    private void DiscardIdlePage(int slot)
    {
        engine.MemUnmap(DataArenaBase + (uint)(slot * SegmentBytes), PageBytes);
        idlePages.Remove(slot);
    }

    private void EvictToFit(int bytes)
    {
        while (mappedDataBytes + idlePages.Count * PageBytes + bytes > DataByteBudget)
            DiscardIdlePage(idlePages.First());
    }

    // One native mapping, one owner, and one exact 16-bit descriptor per slice.
    // All member slots point to the same owner, including the partial final slot.
    private sealed record DataBlock(int FirstSlot, int Bytes)
    {
        public int SlotCount => SlotsFor(Bytes);
        public uint Base => DataArenaBase + (uint)(FirstSlot * SegmentBytes);
        public ushort Selector(int index) => checked((ushort)(FirstDataSelector + (FirstSlot + index) * DescriptorBytes));
    }

    private static int SlotsFor(int bytes) => (bytes + SegmentBytes - 1) / SegmentBytes;
    private static int PageSpan(int length) => (length + PageBytes - 1) & ~(PageBytes - 1);

    int IGuestSegmentPool.MaximumBlockBytes => DataByteBudget;

    // First fit over the bounded GDT. Unrelated holes cannot be joined because
    // compiled Win16 huge-pointer arithmetic advances the selector by eight.
    private int FindFreeRun(int count)
    {
        int available = 0;
        for (int slot = 0; slot < DataSlotLimit; slot++)
        {
            available = slotOwners[slot] is null ? available + 1 : 0;
            if (available == count) return slot + 1 - count;
        }
        return -1;
    }

    private DataBlock? OwnerOf(ushort selector)
    {
        if (selector < FirstDataSelector || selector % DescriptorBytes != 0) return null;
        int slot = (selector - FirstDataSelector) / DescriptorBytes;
        return slot < slotOwners.Length ? slotOwners[slot] : null;
    }

    ushort IGuestSegmentPool.FirstSelectorFor(ushort selector) => OwnerOf(selector)?.Selector(0) ?? 0;

    ushort IGuestSegmentPool.Acquire(int bytes)
    {
        if (!installed) throw new InvalidOperationException("Install the GDT before acquiring data segments.");
        if (bytes <= 0) throw new ArgumentOutOfRangeException(nameof(bytes));
        if (bytes > DataByteBudget) return 0;
        int mappedBytes = PageSpan(bytes);
        if (mappedBytes > DataByteBudget - mappedDataBytes) return 0;

        int first = FindFreeRun(SlotsFor(bytes));
        if (first < 0) return 0;
        var block = new DataBlock(first, bytes);

        // Reserve all pages in one operation. The CPU stays stopped until the
        // descriptors, host bounds and cached data registers all agree.
        if (mappedBytes != PageBytes || !idlePages.Remove(first))
        {
            // A larger allocation can span several cached slot bases.
            for (int i = first; idlePages.Count != 0 && i < first + block.SlotCount; i++)
                if (idlePages.Contains(i)) DiscardIdlePage(i);
            EvictToFit(mappedBytes);
            engine.MemMap(block.Base, mappedBytes, Common.UC_PROT_READ | Common.UC_PROT_WRITE);
        }
        try
        {
            for (int i = 0; i < block.SlotCount; i++)
            {
                uint start = block.Base + (uint)(i * SegmentBytes);
                int length = Math.Min(SegmentBytes, bytes - i * SegmentBytes);
                ushort selector = block.Selector(i);
                engine.MemWrite(start, length == SegmentBytes ? ZeroSegment : new byte[length]);
                engine.MemWrite(GdtBase + selector, SegmentDescriptor16.Encode(start, (ushort)(length - 1), executable: false));
                regions.Add(selector, new(start, length, false));
            }
            RefreshDataRegisters(block);
        }
        catch
        {
            UnmapBlock(block);
            throw;
        }
        Array.Fill(slotOwners, block, first, block.SlotCount);
        mappedDataBytes += mappedBytes;
        return block.Selector(0);
    }

    bool IGuestSegmentPool.TryGrow(ushort selector, int bytes)
    {
        var block = OwnerOf(selector);
        if (block is null || block.SlotCount != 1 || bytes <= block.Bytes || bytes > SegmentBytes ||
            (ushort)Get(X86.UC_X86_REG_SS) == selector) return false;
        int existing = PageSpan(block.Bytes);
        int extra = PageSpan(bytes) - existing;
        if (extra > DataByteBudget - mappedDataBytes) return false;

        // The original mapping may end in the middle of a page. Preserve its bytes,
        // zero all newly visible storage and update both the GDT and the host limit.
        var larger = block with { Bytes = bytes };
        EvictToFit(extra);
        if (extra > 0) engine.MemMap(block.Base + (uint)existing, extra, Common.UC_PROT_READ | Common.UC_PROT_WRITE);
        try
        {
            engine.MemWrite(block.Base + (uint)block.Bytes, new byte[bytes - block.Bytes]);
            engine.MemWrite(GdtBase + selector, SegmentDescriptor16.Encode(block.Base, (ushort)(bytes - 1), executable: false));
            RefreshDataRegisters(larger);
        }
        catch
        {
            engine.MemWrite(GdtBase + selector, SegmentDescriptor16.Encode(block.Base, (ushort)(block.Bytes - 1), executable: false));
            RefreshDataRegisters(block);
            if (extra > 0) engine.MemUnmap(block.Base + (uint)existing, extra);
            throw;
        }
        regions[selector] = new(block.Base, bytes, false);
        slotOwners[block.FirstSlot] = larger;
        mappedDataBytes += extra;
        return true;
    }

    void IGuestSegmentPool.Release(ushort selector)
    {
        var block = OwnerOf(selector);
        if (block is null || block.Selector(0) != selector)
            throw new InvalidOperationException($"No live data block starts at {selector:X4}.");
        if (OwnerOf((ushort)Get(X86.UC_X86_REG_SS)) == block)
            throw new InvalidOperationException("Cannot release the active guest stack.");

        UnmapBlock(block);
        Array.Clear(slotOwners, block.FirstSlot, block.SlotCount);
        mappedDataBytes -= PageSpan(block.Bytes);
    }

    private void UnmapBlock(DataBlock block)
    {
        engine.MemWrite(GdtBase + block.Selector(0), new byte[block.SlotCount * DescriptorBytes]);
        if (ReuseSmallBlockPages && block.Bytes <= PageBytes) idlePages.Add(block.FirstSlot);
        else engine.MemUnmap(block.Base, PageSpan(block.Bytes));
        for (int i = 0; i < block.SlotCount; i++) regions.Remove(block.Selector(i));
    }

    // Changing a GDT entry leaves cached descriptors intact. Reload aliases
    // still held by the guest before resuming with a possibly different limit.
    private void RefreshDataRegisters(DataBlock block)
    {
        ReadOnlySpan<int> registers = [X86.UC_X86_REG_DS, X86.UC_X86_REG_ES, X86.UC_X86_REG_FS, X86.UC_X86_REG_GS];
        foreach (int register in registers)
        {
            long selector = Get(register);
            if (selector >= block.Selector(0) && selector <= block.Selector(block.SlotCount - 1))
                Set(register, selector);
        }
    }

    // Unicorn 2.1.3 can read beyond a data descriptor's inclusive limit in a
    // mapped page. Guard the requested extent for CPU loads/stores as well as
    // the host's checked reads/writes. Install before translating any guest code.
    private void InstallDataBoundsChecks()
    {
        engine.AddMemReadHook((_, address, bytes, _) => CheckDataAccess(address, bytes, false),
            this, DataArenaBase, DataArenaEnd - 1);
        engine.AddMemWriteHook((_, address, bytes, _, _) => CheckDataAccess(address, bytes, true),
            this, DataArenaBase, DataArenaEnd - 1);
    }

    private void CheckDataAccess(long address, int bytes, bool write)
    {
        long relative = address - DataArenaBase;
        ushort selector = (ushort)(FirstDataSelector + relative / SegmentBytes * DescriptorBytes);
        int offset = (int)(relative % SegmentBytes);
        if (regions.TryGetValue(selector, out Region? region) && bytes > 0 && offset <= region.Size - bytes)
            return;

        // As in the code hook, let the managed execution loop report failure.
        hookError ??= new InvalidOperationException(
            $"Invalid heap {(write ? "write" : "read")} at {selector:X4}:{offset:X4}, length {bytes}.");
        engine.EmuStop();
    }
}
