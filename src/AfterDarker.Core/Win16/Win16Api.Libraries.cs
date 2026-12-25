using AfterDarker.Core.Ne;

namespace AfterDarker.Core.Win16;

public sealed partial class Win16Api
{
    // GDI and USER are implemented in the host. Give each one real, distinct
    // guest page for its instance on demand. No Windows image is loaded.
    // See docs/research/marbles.md for the scope of this size model.
    private const int SystemInstanceBytes = 4096;
    private readonly Dictionary<string, ushort> systemInstances = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<ushort, int> libraryReferences = [];

    /// <summary>Resolve a guest library name without filesystem access or recursive guest startup.</summary>
    public ushort LoadLibrary(FarPointer16 fileName)
    {
        const ushort fileNotFound = 2, pathNotFound = 3, outOfMemory = 8;
        string name = ReadGuestName(fileName, "Library name");
        if (name.AsSpan().IndexOfAny('/', '\\', ':') >= 0) return pathNotFound;

        ushort instance;
        if (name.Equals("GDI.EXE", StringComparison.OrdinalIgnoreCase) ||
            name.Equals("USER.EXE", StringComparison.OrdinalIgnoreCase))
        {
            if (!systemInstances.TryGetValue(name, out instance))
            {
                if (State.Memory is not IGuestSegmentPool pool) return outOfMemory;
                instance = pool.Acquire(SystemInstanceBytes);
                if (instance == 0) return outOfMemory;
                try { State.Blocks.Register(instance, new(instance, 0), SystemInstanceBytes); }
                catch
                {
                    pool.Release(instance);
                    throw;
                }
                systemInstances.Add(name, instance);
            }
        }
        else
        {
            if (name.EndsWith(".DLL", StringComparison.OrdinalIgnoreCase)) name = name[..^4];
            instance = State.FindStartedLibrary(name);
            if (instance == 0) return fileNotFound;
        }

        libraryReferences[instance] = checked(libraryReferences.GetValueOrDefault(instance) + 1);
        return instance;
    }

    /// <summary>Release one explicit reference. Static imports and system instances stay pinned for this guest.</summary>
    public void FreeLibrary(ushort instance)
    {
        int count = libraryReferences.GetValueOrDefault(instance);
        if (count == 0)
            throw new InvalidOperationException($"Unbalanced FreeLibrary({instance:X4}).");
        if (count == 1) libraryReferences.Remove(instance);
        else libraryReferences[instance] = count - 1;
    }
}
