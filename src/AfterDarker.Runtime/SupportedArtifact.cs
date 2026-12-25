namespace AfterDarker.Runtime;

/// <summary>An original module revision accepted by the runtime, independent of its local filename.</summary>
/// <param name="Id">Stable original-module identity, scoped to After Darker.</param>
/// <param name="DisplayName">Human-readable name of the original.</param>
/// <param name="Sha256">Exact supported bytes; other revisions remain unsupported.</param>
public sealed record SupportedArtifact(string Id, string DisplayName, string Sha256)
{
    private static readonly IReadOnlyList<GuestLibraryRequirement> AquaticLibraries =
        Array.AsReadOnly(new GuestLibraryRequirement[]
        {
            new("AD_RSRC", GuestLibrary.AfterDarkResourcesSha256),
            new("WIN87EM", GuestLibrary.Win87EmSha256)
        });

    /// <summary>Exact guest dependencies required to make this revision eligible for rotation.</summary>
    public IReadOnlyList<GuestLibraryRequirement> RequiredLibraries =>
        Sha256 == SupportedModules.AquaticRealmSha256 ? AquaticLibraries : [];
}

/// <summary>A particular resident library and revision. The filename only narrows discovery.</summary>
public sealed record GuestLibraryRequirement(string Name, string Sha256)
{
    /// <summary>Guest DLL filename in a private collection.</summary>
    public string FileName => Name + ".DLL";
}
