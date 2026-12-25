using System.Security.Cryptography;

namespace AfterDarker.Runtime;

/// <summary>A supported original and its user-owned location. No file bytes are retained by discovery.</summary>
public sealed record LocalAfterDarkArtifact(SupportedArtifact Identity, string Path)
{
    internal IReadOnlyDictionary<string, string> CompanionPaths { get; init; } = new Dictionary<string, string>();
}

/// <summary>Private guest inputs prepared off the UI thread. No native library is loaded into the host.</summary>
public sealed record AfterDarkFiles(byte[] Module, IReadOnlyList<GuestLibrary> Libraries)
{
    /// <summary>The optional external map, separate from both executables and embedded resources.</summary>
    public byte[]? Bitmap { get; init; }
}

/// <summary>Discovery results, including readable reasons for skipped inputs. Scanning never runs guest code.</summary>
public sealed record AfterDarkDiscovery(IReadOnlyList<LocalAfterDarkArtifact> Artifacts, IReadOnlyList<string> Diagnostics);

/// <summary>Find supported revisions recursively, preserving distinct bytes and deduplicating identical copies.</summary>
public static class AfterDarkLibrary
{
    /// <summary>Bound file reads well above current supported module sizes.</summary>
    public const int MaximumFileBytes = 4 * 1024 * 1024;

    /// <summary>Scan off the calling thread. Unreadable directories and reparse points are skipped.</summary>
    public static Task<AfterDarkDiscovery> DiscoverAsync(string directory, CancellationToken stop = default) => Task.Run(() =>
    {
        var artifacts = new List<LocalAfterDarkArtifact>();
        var candidates = new List<LocalAfterDarkArtifact>();
        var requirements = SupportedModules.Artifacts.SelectMany(item => item.RequiredFiles).Distinct().ToArray();
        var companionPaths = new Dictionary<string, string>();
        var diagnostics = new List<string>();
        var hashes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
            return new AfterDarkDiscovery(artifacts, ["Choose an existing After Dark module folder in settings."]);
        try
        {
            var options = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true,
                AttributesToSkip = FileAttributes.ReparsePoint, MaxRecursionDepth = 32 };
            int visited = 0;
            foreach (string path in Directory.EnumerateFiles(directory, "*", options))
            {
                stop.ThrowIfCancellationRequested();
                if (++visited > 10000) { diagnostics.Add("Stopped after 10,000 files; choose a smaller collection folder."); break; }
                string filename = Path.GetFileName(path);
                bool helper = requirements.Any(r => filename.Equals(r.FileName, StringComparison.OrdinalIgnoreCase));
                if (!helper && !filename.EndsWith(".ad", StringComparison.OrdinalIgnoreCase) &&
                    !filename.EndsWith(".ad.dll", StringComparison.OrdinalIgnoreCase) &&
                    !filename.Equals("ADW30.EXE", StringComparison.OrdinalIgnoreCase)) continue;
                try
                {
                    byte[] bytes = ReadBounded(path);
                    string hash = Convert.ToHexString(SHA256.HashData(bytes));
                    if (helper)
                    {
                        if (requirements.Any(r => r.Sha256 == hash && filename.Equals(r.FileName, StringComparison.OrdinalIgnoreCase)))
                            companionPaths.TryAdd(hash, Path.GetFullPath(path));
                        else diagnostics.Add($"Unsupported companion file revision: {path}");
                        continue;
                    }
                    var identity = SupportedModules.FindByHash(hash);
                    if (identity is null) diagnostics.Add($"Unsupported revision: {path}");
                    else if (hashes.Add(identity.Sha256)) candidates.Add(new(identity, Path.GetFullPath(path)));
                }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException)
                { diagnostics.Add($"Skipped {path}: {error.Message}"); }
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
        { diagnostics.Add($"Unable to finish discovery: {error.Message}"); }
        // Resolve after walking the tree. A helper can appear after its client or in a sibling folder.
        foreach (var candidate in candidates)
        {
            var missing = candidate.Identity.RequiredFiles.Where(r => !companionPaths.ContainsKey(r.Sha256)).ToArray();
            if (missing.Length == 0)
                artifacts.Add(candidate with { CompanionPaths = companionPaths });
            else
                diagnostics.Add($"Skipped {candidate.Identity.DisplayName}. Missing verified " +
                    string.Join(", ", missing.Select(r => r.FileName)) + ".");
        }
        return new AfterDarkDiscovery(artifacts.AsReadOnly(), diagnostics.AsReadOnly());
    }, stop);

    /// <summary>Read and revalidate the actual selected bytes, detecting replacement after discovery.</summary>
    public static byte[] ReadVerified(LocalAfterDarkArtifact artifact)
    {
        byte[] bytes = ReadBounded(artifact.Path);
        if (!Convert.ToHexString(SHA256.HashData(bytes)).Equals(artifact.Identity.Sha256, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException($"The discovered {artifact.Identity.DisplayName} file has changed; rescan the collection.");
        return bytes;
    }

    /// <summary>Revalidate the module and all of its selected libraries immediately before playback.</summary>
    public static AfterDarkFiles ReadForPlayback(LocalAfterDarkArtifact artifact) =>
        ReadCompanions(artifact, ReadVerified(artifact));

    private static AfterDarkFiles ReadCompanions(LocalAfterDarkArtifact artifact, byte[] module)
    {
        var files = new AfterDarkFiles(module, ReadLibraries(artifact));
        if (artifact.Identity.RequiredBitmap is not { } bitmap) return files;
        if (!artifact.CompanionPaths.TryGetValue(bitmap.Sha256, out string? path))
            throw new InvalidDataException($"Missing {bitmap.FileName}. Rescan the collection.");
        byte[] bytes = ReadBounded(path);
        if (Convert.ToHexString(SHA256.HashData(bytes)) != bitmap.Sha256)
            throw new InvalidDataException($"The discovered {bitmap.FileName} file has changed. Rescan the collection.");
        return files with { Bitmap = bytes };
    }

    private static GuestLibrary[] ReadLibraries(LocalAfterDarkArtifact artifact) =>
        artifact.Identity.RequiredLibraries.Select(required =>
        {
            if (!artifact.CompanionPaths.TryGetValue(required.Sha256, out string? path))
                throw new InvalidDataException($"Missing {required.FileName} for {artifact.Identity.DisplayName}. Rescan the collection.");
            return new GuestLibrary(required.Name, required.Sha256, ReadBounded(path));
        }).ToArray();

    /// <summary>Open a manually selected file. For a linked original use the same bounded discovery as rotation.</summary>
    public static async Task<AfterDarkFiles> ReadFileAsync(string path, CancellationToken stop = default)
    {
        string fullPath = Path.GetFullPath(path);
        byte[] bytes = await Task.Run(() => ReadBounded(fullPath), stop).ConfigureAwait(false);
        var identity = SupportedModules.IdentifyArtifact(bytes);
        if (!identity.RequiredFiles.Any()) return new(bytes, []);

        // An imported collection has AFTERDRK/AD20 and WINDOWS under a common root.
        // A flat collection can keep the DLLs beside the saver. Never use the host DLL search path.
        var folder = new FileInfo(fullPath).Directory!;
        if (folder.Parent?.Name.Equals("AFTERDRK", StringComparison.OrdinalIgnoreCase) == true &&
            folder.Parent.Parent is { } collection)
            folder = collection;
        var discovered = await DiscoverAsync(folder.FullName, stop).ConfigureAwait(false);
        var match = discovered.Artifacts.FirstOrDefault(item => item.Identity == identity)
            ?? throw new InvalidDataException($"{identity.DisplayName} needs verified copies of " +
                string.Join(", ", identity.RequiredFiles.Select(r => r.FileName)) + " in the collection.");
        return await Task.Run(() => ReadCompanions(match, bytes), stop).ConfigureAwait(false);
    }

    private static byte[] ReadBounded(string path)
    {
        using var stream = File.OpenRead(path);
        if (stream.Length is < 1 or > MaximumFileBytes) throw new InvalidDataException("Module size is outside the discovery limit.");
        byte[] bytes = new byte[(int)stream.Length];
        stream.ReadExactly(bytes);
        return bytes;
    }
}
