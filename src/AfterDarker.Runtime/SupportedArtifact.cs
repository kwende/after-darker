namespace AfterDarker.Runtime;

/// <summary>An original module revision accepted by the runtime, independent of its local filename.</summary>
/// <param name="Id">Stable original-module identity, scoped to After Darker.</param>
/// <param name="DisplayName">Human-readable name of the original.</param>
/// <param name="Sha256">Exact supported bytes; other revisions remain unsupported.</param>
public sealed record SupportedArtifact(string Id, string DisplayName, string Sha256)
{
    private static readonly IReadOnlyList<GuestLibraryRequirement> ResourceLibraries =
        Array.AsReadOnly(new GuestLibraryRequirement[]
        {
            new("AD_RSRC", GuestLibrary.AfterDarkResourcesSha256),
            new("WIN87EM", GuestLibrary.Win87EmSha256)
        });

    /// <summary>Exact guest dependencies required to make this revision eligible for rotation.</summary>
    public IReadOnlyList<GuestLibraryRequirement> RequiredLibraries =>
        Sha256 is SupportedModules.AquaticRealmSha256 or SupportedModules.ClocksSha256 or SupportedModules.GlobeSha256
            or SupportedModules.MarblesSha256
            ? ResourceLibraries : [];

    /// <summary>Separate data file used by the selected profile, never linked as an executable.</summary>
    public GuestBitmapRequirement? RequiredBitmap => Sha256 == SupportedModules.GlobeSha256
        ? new("EARTH.BMP", GlobeProfile.EarthSha256) : null;

    internal IEnumerable<(string FileName, string Sha256)> RequiredFiles
    {
        get
        {
            foreach (var library in RequiredLibraries) yield return (library.FileName, library.Sha256);
            if (RequiredBitmap is { } bitmap) yield return (bitmap.FileName, bitmap.Sha256);
        }
    }
}

/// <summary>Exact bitmap revision identified by the collection scanner.</summary>
public sealed record GuestBitmapRequirement(string FileName, string Sha256);

/// <summary>A particular resident library and revision. The filename only narrows discovery.</summary>
public sealed record GuestLibraryRequirement(string Name, string Sha256)
{
    /// <summary>Guest DLL filename in a private collection.</summary>
    public string FileName => Name + ".DLL";
}
