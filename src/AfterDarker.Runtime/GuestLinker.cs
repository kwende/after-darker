using AfterDarker.Core.Ne;
using AfterDarker.Core.Win16;

namespace AfterDarker.Runtime;

/// <summary>A dependency prepared for a single session. Its data selector doubles as HINSTANCE.</summary>
internal sealed record LinkedLibrary(GuestLibrary Source, NeLoadPlan Plan)
{
    public PreparedNeSegment Data => Plan.Image.Header.AutomaticDataSegment == 0
        ? Plan.Segments.Single(s => s.Source.IsData)
        : Plan.Segments.Single(s => s.Source.Number == Plan.Image.Header.AutomaticDataSegment);
    public ushort Instance => Data.Placement.Selector;
}

/// <summary>Resolve all static imports before installing descriptors or executing any image.</summary>
/// <remarks>Keep the root at its usual selectors. Dependencies start before their consumers,
/// but their code and data occupy later slots. See docs/architecture.md, section 3.6.</remarks>
internal sealed class GuestLinker
{
    public NeLoadPlan Root { get; }
    public SessionMemoryLayout Layout { get; }
    public ushort WindowsFlags { get; }
    public IReadOnlyList<LinkedLibrary> Dependencies { get; }
    public IReadOnlyList<Win16Imports.ImportEntry> Bindings { get; }

    public GuestLinker(byte[] file, IReadOnlyList<GuestLibrary> libraries, bool enableDrawing,
        bool trapUnknown = false, bool retainX87 = false, bool embedded = false)
    {
        var image = NeReader.Read(file);
        if (embedded && libraries.Count != 0)
            throw new NotSupportedException("The embedded dispatcher requires its private DGROUP stack.");
        if (libraries.Count > SegmentedGuest.MaximumSegments - 4)
            throw new NotSupportedException("Too many static Win16 dependencies.");
        var order = DependencyOrder(image, libraries);
        int segments = image.Segments.Count + order.Sum(lib => lib.Image.Segments.Count);
        if (segments + 4 > SegmentedGuest.MaximumSegments)
            throw new NotSupportedException($"Guest needs {segments} image segments and four host slots.");
        Layout = new SessionMemoryLayout(segments);
        WindowsFlags = embedded ? StarryNightProfile.WindowsFlags : Win16ApiState.DefaultWindowsFlags;

        var supplied = order.Select(lib => lib.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        // Constants use offset-only relocations. WINFLAGS selects the DOS clock
        // path in Starry Night. These values describe the shared guest layout.
        ushort? Constant(NeImport import)
        {
            if ((!embedded && order.Count == 0) || supplied.Contains(import.Module) ||
                !import.Module.Equals("KERNEL", StringComparison.OrdinalIgnoreCase)) return null;
            if (string.Equals(import.Name, "__WINFLAGS", StringComparison.OrdinalIgnoreCase)) return WindowsFlags;
            return import.Ordinal switch
            {
                113 => 3,      // __AHSHIFT
                114 => 8,      // __AHINCR
                178 => WindowsFlags,  // __WINFLAGS
                _ => null
            };
        }

        // Bind the union once. Per-image trap numbering would alias unrelated imports.
        var images = order.Select(library => library.Image).Prepend(image).ToArray();
        var hostImports = images.SelectMany(i => i.Imports)
            .Where(i => !supplied.Contains(i.Module) && Constant(i) is null)
            .Select(Canonical).Distinct();
        Bindings = Win16Imports.BindImports(hostImports, Layout.Gateway, enableDrawing, embedded || trapUnknown);
        var gateways = Bindings.ToDictionary(b => b.Import, b => b.Address);
        var linked = new Dictionary<string, LinkedLibrary>(StringComparer.OrdinalIgnoreCase);
        var dependencies = new List<LinkedLibrary>();
        int placed = image.Segments.Count;
        foreach (var library in order)
        {
            ushort first = checked((ushort)((placed + 1) * SegmentedGuest.DescriptorBytes));
            var placements = NeLoadPlan.PlaceSegments(library.Image, first, SessionMemoryLayout.LinearBase(first));
            bool resources = library.Sha256 == GuestLibrary.AfterDarkResourcesSha256;
            // AD_RSRC #69 uses its arguments directly. Preserve its DS-independent
            // entry only for the inspected revision. Other prologues stay checked.
            var plan = Prepare(library.File, library.Image, placements, library.Name, resources, false,
                resources ? new HashSet<NeAddress> { new(2, 0x2265) } : null,
                explicitData: library.Sha256 == GuestLibrary.Win87EmSha256);
            var dependency = new LinkedLibrary(library, plan);
            dependencies.Add(dependency);
            linked.Add(library.Name, dependency);
            placed += library.Image.Segments.Count;
        }
        Dependencies = dependencies.AsReadOnly();
        Root = Prepare(file, image, NeLoadPlan.PlaceSegments(image), "screensaver", retainX87 || embedded, embedded);

        NeLoadPlan Prepare(byte[] bytes, NeImage source, IReadOnlyList<NeSegmentPlacement> placements,
            string caller, bool keepX87, bool isEmbedded, IReadOnlySet<NeAddress>? independent = null,
            bool explicitData = false)
        {
            foreach (var relocation in source.Relocations)
                if (relocation.Import is { } import && Constant(import) is not null &&
                    relocation.AddressType != NeFormat.AddressTypes.Offset16)
                    throw new InvalidDataException($"{caller}: expected an offset-only KERNEL constant.");

            FarPointer16 Resolve(NeImport import)
            {
                if (Constant(import) is ushort value) return new(Layout.Gateway, value);
                if (!linked.TryGetValue(import.Module, out var dependency)) return gateways[Canonical(import)];
                var target = dependency.Plan.Image;
                var entry = import.Name is { } name ? target.FindExport(name) :
                    target.Entries.SingleOrDefault(e => e.Exported && e.Ordinal == import.Ordinal);
                if (entry?.Address is not NeAddress address)
                    throw new NotSupportedException($"{caller}: missing code export {import.Module}!{import.Name ?? $"#{import.Ordinal}"}.");
                return dependency.Plan.ResolveCode(address);
            }

            return NeLoadPlan.CreateWithImportResolver(bytes, placements, Resolve, retainX87: keepX87,
                embeddedModule: isEmbedded, allowZeroSelectorAddends: order.Count != 0, dataIndependentExports: independent,
                allowExplicitData: explicitData);
        }
    }

    // Win16 names are case-insensitive. Preserve ordinal and named imports as distinct identities.
    private static NeImport Canonical(NeImport import) =>
        new(import.Module.ToUpperInvariant(), import.Ordinal, import.Name?.ToUpperInvariant());

    private static List<GuestLibrary> DependencyOrder(NeImage root, IReadOnlyList<GuestLibrary> libraries)
    {
        var order = new List<GuestLibrary>();
        if (libraries.Count == 0) return order;
        var byName = new Dictionary<string, GuestLibrary>(StringComparer.OrdinalIgnoreCase);
        var rootName = root.Names.FirstOrDefault(n => n.Resident && n.Ordinal == 0)?.Text;
        foreach (var library in libraries)
            if (library.Name.Equals(rootName, StringComparison.OrdinalIgnoreCase) || !byName.TryAdd(library.Name, library))
                throw new InvalidDataException($"Duplicate Win16 image {library.Name}.");

        var visiting = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var finished = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        Visit(root);
        if (order.Count != libraries.Count)
            throw new InvalidDataException($"Unreferenced Win16 library {byName.Keys.First(name => !finished.Contains(name))}.");
        return order;

        void Visit(NeImage image)
        {
            foreach (var import in image.Imports)
            {
                if (import.Module.Equals(rootName, StringComparison.OrdinalIgnoreCase))
                    throw new NotSupportedException($"Cyclic dependency on {rootName}.");
                if (!byName.TryGetValue(import.Module, out var next) || finished.Contains(next.Name)) continue;
                if (!visiting.Add(next.Name)) throw new NotSupportedException($"Cyclic dependency on {next.Name}.");
                Visit(next.Image);
                visiting.Remove(next.Name);
                finished.Add(next.Name);
                order.Add(next);
            }
        }
    }
}
