using AfterDarker.Core.Ne;
using AfterDarker.Core.Rendering;

namespace AfterDarker.Core.Win16;

public sealed partial class Win16Api
{
    /// <summary>Load RT_BITMAP by ordinal or checked guest ANSI name and create a guest-owned bitmap.</summary>
    /// <remarks>MAKEINTRESOURCE encodes the numeric ID with selector zero; it must not be dereferenced.
    /// Every successful load owns a fresh bitmap, released through DeleteObject. See docs/ne-bitmap-resources.md.</remarks>
    public ushort LoadBitmap(ushort instance, FarPointer16 name)
    {
        if (State.ModuleResources is null) throw new NotSupportedException("No module resource catalog was supplied.");
        if (State.ResourcesFor(instance) is not { } resources) return 0;
        var identifier = ReadIdentifier(name);
        byte[]? payload = resources.Catalog.Find(new(NeFormat.ResourceTypes.Bitmap, null), identifier);
        return payload is null ? (ushort)0 : Drawing.CreateBitmap(DibBitmapDecoder.Decode(payload));
    }

    private NeResourceIdentifier ReadIdentifier(FarPointer16 name)
    {
        NeResourceIdentifier identifier;
        if (name.Selector == 0) identifier = new(name.Offset, null);
        else
        {
            string text = ReadGuestName(name, "Resource name");
            identifier = text.StartsWith('#') && ushort.TryParse(text.AsSpan(1), out ushort number)
                ? new(number, null) : new(null, text);
        }
        return identifier;
    }

    // The resolved directory row distinguishes equal IDs under different types.
    // Find retains a bounded resident mapping for the session, Load publishes
    // the handle to GlobalLock, Free withdraws it after the final unlock.
    private sealed record ResidentResource(ushort Instance, NeResource Entry, FarPointer16 Address);
    private readonly Dictionary<ushort, ResidentResource> rawResources = [];
    private readonly HashSet<ushort> loadedResources = [];
    /// <summary>Resident handles that have yet to receive FreeResource.</summary>
    public int LoadedResourceCount => loadedResources.Count;

    /// <summary>Register a checked, mapped RT_RCDATA payload before installing the guest descriptors.</summary>
    public void RegisterRawResource(ushort id, FarPointer16 address, int size)
    {
        var owner = State.ModuleResources ?? throw new InvalidOperationException("No module resource catalog.");
        var entry = owner.Catalog.Resolve(new(10, null), new(id, null));
        if (address.Selector == 0 || size <= 0 || entry?.Length != size ||
            rawResources.Values.Any(r => r.Instance == owner.Instance && r.Entry == entry))
            throw new ArgumentException("Expected a unique resident raw resource.");
        _ = State.Memory.Read(address, size);
        rawResources.Add(address.Selector, new(owner.Instance, entry, address));
    }

    /// <summary>Resolve by explicit HINSTANCE even if the calling library has a different DS.</summary>
    public ushort FindResource(ushort instance, FarPointer16 name, FarPointer16 type)
    {
        if (State.ResourcesFor(instance) is not { } resources) return 0;
        var entry = resources.Catalog.Resolve(ReadIdentifier(type), ReadIdentifier(name));
        if (entry is null) return 0;
        foreach (var (handle, resource) in rawResources)
            if (resource.Instance == instance && resource.Entry == entry) return handle;

        // Preserve the pre-mapped single-image contract. Linked images may also
        // request custom data by name. The guest owns its format and interpretation.
        if (!State.HasDependencies || State.Memory is not IGuestSegmentPool pool) return 0;
        if (entry.Length is < 1 or > 65536)
            throw new NotSupportedException($"Resource length {entry.Length} needs more than one guest segment or is empty.");
        ushort selector = pool.Acquire(entry.Length);
        if (selector == 0) return 0;
        try
        {
            var address = new FarPointer16(selector, 0);
            State.Memory.Write(address, resources.Catalog.Find(entry.Type, entry.Id)!);
            rawResources.Add(selector, new(instance, entry, address));
            return selector;
        }
        catch
        {
            pool.Release(selector);
            throw;
        }
    }

    /// <summary>Publish a resident block once. Duplicate loads are outside the supported path.</summary>
    public ushort LoadResource(ushort instance, ushort handle)
    {
        if (!rawResources.TryGetValue(handle, out var resource) || resource.Instance != instance ||
            loadedResources.Contains(handle)) return 0;
        State.Blocks.Register(handle, resource.Address, resource.Entry.Length);
        loadedResources.Add(handle);
        return handle;
    }

    /// <summary>Return the guest pointer in DX:AX. The guest balances this with GlobalUnlock.</summary>
    public FarPointer16 LockResource(ushort handle) =>
        loadedResources.Contains(handle) ? State.Blocks.Lock(handle) : default;

    /// <summary>Win16 returns zero on successful release.</summary>
    public ushort FreeResource(ushort handle)
    {
        if (!loadedResources.Contains(handle) || !State.Blocks.Unregister(handle)) return 1;
        loadedResources.Remove(handle);
        return 0;
    }
}
