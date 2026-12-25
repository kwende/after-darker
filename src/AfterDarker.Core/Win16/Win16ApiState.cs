using AfterDarker.Core.Ne;

namespace AfterDarker.Core.Win16;

/// <summary>Per-guest state and explicit host policy, separate from the API implementations.</summary>
public sealed class Win16ApiState
{
    public const uint DefaultWindowsVersion = 0x00000A03;
    // Win16 SDK, win16.h. Standard mode implies protected mode. This is
    // the guest's advertised configuration, independent of the host CPU.
    private const ushort ProtectedMode = 0x0001, Cpu286 = 0x0002, StandardMode = 0x0010, Coprocessor = 0x0400;
    public const ushort DefaultWindowsFlags = ProtectedMode | Cpu286 | StandardMode | Coprocessor;
    public const uint DefaultInitialTick = 0x12345678, DefaultTickStep = 16;
    public IGuestMemory16 Memory { get; }
    public GuestGlobalBlocks Blocks { get; }
    /// <summary>Optional immutable file supplied to this guest. The cursor belongs to this session alone.</summary>
    public Win16FileInput? InputFile { get; init; }
    internal int? InputPosition { get; set; }
    public bool HasOpenFile => InputPosition.HasValue;
    public LocalHeapReservation ReservedHeap { get; }
    public LocalHeapReservation? InitializedHeap => LocalHeap is null ? null : ReservedHeap;
    /// <summary>Mapped bytes available after the heap start, including explicitly supplied growth room.</summary>
    public int LocalHeapCapacityBytes { get; }
    /// <summary>Allocator published only by successful LocalInit; allocation state belongs to this guest alone.</summary>
    public Win16LocalHeap? LocalHeap => LocalHeapFor(ReservedHeap.Start.Selector);
    public FarPointer16? Environment { get; }
    public uint WindowsVersion { get; }
    /// <summary>Shared by the __WINFLAGS offset constant and the DWORD GetWinFlags reply.</summary>
    public ushort WindowsFlags { get; init; } = DefaultWindowsFlags;
    public bool LocalInitSucceeds { get; }
    public IWin16Clock Clock { get; }
    public uint? LastReturnedTick { get; internal set; }
    public Win16Drawing? Drawing { get; init; }
    /// <summary>File resources belonging to the loaded guest DLL, independent of mapped code/data segments.</summary>
    public Win16ModuleResources? ModuleResources { get; init; }

    // One Windows world per guest. DS selects a local heap, while a resource
    // call supplies its own HINSTANCE, which may belong to a different image.
    private readonly Dictionary<ushort, Win16ModuleResources> dependencies = [];
    private readonly Dictionary<string, ushort> startedLibraries = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<ushort, LocalHeapReservation> reservations = [];
    private readonly Dictionary<ushort, InitializedDataSegment> initializedSegments = [];

    // LocalInit publishes the allocator and one lock on its enclosing DGROUP together.
    // A segment lock can outlive a phase. It is neither a host-record borrow nor
    // a lock on an allocation inside the heap. See docs/win16-implementations.md.
    private sealed class InitializedDataSegment(Win16LocalHeap heap)
    {
        public Win16LocalHeap Heap { get; } = heap;
        public byte LockCount { get; set; } = 1;
    }

    internal bool HasDependencies => dependencies.Count != 0;
    internal Win16ModuleResources? ResourcesFor(ushort instance) =>
        ModuleResources?.Instance == instance ? ModuleResources : dependencies.GetValueOrDefault(instance);

    /// <summary>Register a mapped dependency before executing any DLL startup.</summary>
    public void RegisterLibrary(Win16ModuleResources resources, LocalHeapReservation? heap)
    {
        ushort instance = resources.Instance;
        if (instance == 0 || instance == ReservedHeap.Start.Selector || ResourcesFor(instance) is not null)
            throw new ArgumentException("A library needs a distinct instance selector.");
        if (heap is not null)
        {
            if (heap.Start.Selector != instance || heap.Length <= 0 || heap.Start.Offset + (long)heap.Length > 65536)
                throw new ArgumentException("The local heap must belong to the library's data segment.");
            _ = Memory.Read(heap.Start, heap.Length);
            reservations.Add(instance, heap);
        }
        dependencies.Add(instance, resources);
    }

    /// <summary>Only publish a mapped, statically pinned image after successful startup.</summary>
    public void PublishLibrary(string name, ushort instance)
    {
        if (!dependencies.ContainsKey(instance) || instance < 32 || startedLibraries.ContainsValue(instance))
            throw new ArgumentException("LoadLibrary needs a distinct mapped instance outside the Win16 error range.");
        startedLibraries.Add(name, instance);
    }

    /// <summary>Stop publishing the instance before entering its WEP.</summary>
    public void WithdrawLibrary(string name)
    {
        if (!startedLibraries.Remove(name)) throw new InvalidOperationException($"Library {name} was not started.");
    }

    internal ushort FindStartedLibrary(string name) => startedLibraries.GetValueOrDefault(name);

    /// <summary>Lookup by the owning DGROUP. No implicit fallback to the main module.</summary>
    public Win16LocalHeap? LocalHeapFor(ushort selector) => initializedSegments.GetValueOrDefault(selector)?.Heap;

    /// <summary>Count locks on the automatic data segment itself, including the initial LocalInit lock.</summary>
    public byte SegmentLockCount(ushort selector) => initializedSegments.GetValueOrDefault(selector)?.LockCount ?? 0;

    internal LocalHeapReservation? ReservationFor(ushort selector) => reservations.GetValueOrDefault(selector);
    internal void InitializeHeap(LocalHeapReservation reservation)
    {
        int capacity = reservation == ReservedHeap ? LocalHeapCapacityBytes : reservation.Length;
        var heap = new Win16LocalHeap(Memory, reservation, capacity);
        initializedSegments.Add(reservation.Start.Selector, new(heap));
    }

    internal ushort LockDataSegment(ushort selector)
    {
        // GlobalFlags exposes a byte-sized count. Fail the request rather than wrapping.
        if (!initializedSegments.TryGetValue(selector, out var segment) || segment.LockCount == byte.MaxValue)
            return 0;
        segment.LockCount++;
        return selector;
    }

    internal bool UnlockDataSegment(ushort selector)
    {
        if (!initializedSegments.TryGetValue(selector, out var segment))
            throw new NotSupportedException($"UnlockSegment requires a data segment initialized by LocalInit, got {selector:X4}.");
        if (segment.LockCount == 0)
            throw new InvalidOperationException($"Unbalanced UnlockSegment({selector:X4}).");
        return --segment.LockCount != 0;
    }

    public Win16ApiState(IGuestMemory16 memory, LocalHeapReservation reservedHeap,
        FarPointer16? environment = null, uint windowsVersion = DefaultWindowsVersion,
        bool localInitSucceeds = true, uint initialTick = DefaultInitialTick, uint tickStep = DefaultTickStep,
        IWin16Clock? clock = null, int? localHeapCapacityBytes = null)
    {
        if (reservedHeap.Start.Selector == 0 || reservedHeap.Length <= 0 ||
            reservedHeap.Start.Offset + (long)reservedHeap.Length > 65536)
            throw new ArgumentException("Invalid local heap reservation.");
        _ = memory.Read(reservedHeap.Start, reservedHeap.Length);
        if (environment is FarPointer16 address &&
            (address.Selector == 0 || !memory.Read(address, 2).SequenceEqual(new byte[2])))
            throw new ArgumentException("Supply a mapped double-NUL empty DOS environment.");
        Memory = memory;
        Blocks = new(memory);
        ReservedHeap = reservedHeap;
        reservations.Add(reservedHeap.Start.Selector, reservedHeap);
        LocalHeapCapacityBytes = localHeapCapacityBytes ?? reservedHeap.Length;
        if (LocalHeapCapacityBytes < reservedHeap.Length || reservedHeap.Start.Offset + (long)LocalHeapCapacityBytes > 65536)
            throw new ArgumentException("Local heap capacity must contain its initial reservation within one segment.");
        _ = memory.Read(reservedHeap.Start, LocalHeapCapacityBytes);
        Environment = environment;
        WindowsVersion = windowsVersion;
        LocalInitSucceeds = localInitSucceeds;
        Clock = clock ?? new SteppingWin16Clock(initialTick, tickStep);
    }
}
