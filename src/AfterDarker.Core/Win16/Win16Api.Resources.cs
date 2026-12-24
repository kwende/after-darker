using System.Text;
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
        Win16ModuleResources resources = State.ModuleResources ?? throw new NotSupportedException("No module resource catalog was supplied.");
        if (instance != resources.Instance) return 0;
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
            var bytes = new List<byte>();
            for (int index = 0; ; index++)
            {
                if (index == 255 || (long)name.Offset + index >= 65536)
                    throw new InvalidDataException("Resource name is not terminated within the supported guest bounds.");
                byte character = State.Memory.Read(new(name.Selector, (ushort)(name.Offset + index)), 1)[0];
                if (character == 0) break;
                bytes.Add(character);
            }
            string text = Encoding.Latin1.GetString(bytes.ToArray());
            identifier = text.StartsWith('#') && ushort.TryParse(text.AsSpan(1), out ushort number)
                ? new(number, null) : new(null, text);
        }
        return identifier;
    }

    // RT_RCDATA stays resident in pre-mapped guest memory. A successful load
    // publishes its handle to GlobalLock. Free cannot retire a locked block.
    private readonly Dictionary<ushort, (ushort Id, FarPointer16 Address, int Size)> rawResources = [];
    private readonly HashSet<ushort> loadedResources = [];
    /// <summary>Resident handles that have yet to receive FreeResource.</summary>
    public int LoadedResourceCount => loadedResources.Count;

    /// <summary>Register a checked, mapped RT_RCDATA payload before installing the guest descriptors.</summary>
    public void RegisterRawResource(ushort id, FarPointer16 address, int size)
    {
        if (address.Selector == 0 || size <= 0 || rawResources.Values.Any(r => r.Id == id))
            throw new ArgumentException("Expected a unique resident raw resource.");
        _ = State.Memory.Read(address, size);
        rawResources.Add(address.Selector, (id, address, size));
    }

    /// <summary>Resolve a numeric or named raw resource in this instance only.</summary>
    public ushort FindResource(ushort instance, FarPointer16 name, FarPointer16 type)
    {
        if (State.ModuleResources is not { } resources || instance != resources.Instance) return 0;
        var entry = resources.Catalog.Resolve(ReadIdentifier(type), ReadIdentifier(name));
        if (entry?.Type.Number != 10) return 0;
        return rawResources.SingleOrDefault(pair => pair.Value.Id == entry.Id.Number).Key;
    }

    /// <summary>Publish a resident block once. Duplicate loads are outside the supported path.</summary>
    public ushort LoadResource(ushort instance, ushort handle)
    {
        if (State.ModuleResources?.Instance != instance || !rawResources.TryGetValue(handle, out var resource) ||
            loadedResources.Contains(handle)) return 0;
        State.Blocks.Register(handle, resource.Address, resource.Size);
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
