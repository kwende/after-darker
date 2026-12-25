using System.Security.Cryptography;
using AfterDarker.Core.Ne;

namespace AfterDarker.Runtime;

/// <summary>An explicitly chosen, hash-checked Win16 dependency. No filesystem search or native loading.</summary>
/// <remarks>Supply a known digest separately from the local file. A session prepares its own relocated copy.</remarks>
public sealed class GuestLibrary
{
    /// <summary>Identity of the Windows 98 collection's AD_RSRC build. See docs/research/ad-rsrc-investigation.md.</summary>
    public const string AfterDarkResourcesSha256 = "901C15E7FA5E5D9F482806E9C535B3864DB56391CF42B74720AA0F859B60C1C8";

    /// <summary>Windows 98 WIN87EM with explicit data selector relocations and no automatic DGROUP.</summary>
    public const string Win87EmSha256 = "30D6B965D45EDDF306268C9526B01494DF4841B8B530BAB2654C379E1CF49DB2";

    /// <summary>Resident NE module name used by import records, independent of the filename.</summary>
    public string Name { get; }
    /// <summary>Digest of the private, unrelocated image.</summary>
    public string Sha256 { get; }
    internal byte[] File { get; }
    internal NeImage Image { get; }

    /// <summary>Validate the expected revision and resident name before a session maps any code.</summary>
    public GuestLibrary(string moduleName, string expectedSha256, ReadOnlySpan<byte> file)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(moduleName);
        if (file.Length is 0 or > AfterDarkLibrary.MaximumFileBytes)
            throw new ArgumentOutOfRangeException(nameof(file));
        File = file.ToArray();
        Sha256 = Convert.ToHexString(SHA256.HashData(File));
        if (!Sha256.Equals(expectedSha256, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException($"{moduleName} requires SHA-256 {expectedSha256}.");
        Image = NeReader.Read(File);
        var names = Image.Names.Where(n => n.Resident && n.Ordinal == 0).ToArray();
        if (names.Length != 1)
            throw new InvalidDataException($"Expected a unique resident name for {moduleName}.");
        Name = names[0].Text;
        if (!Image.Header.IsLibrary || !Name.Equals(moduleName, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException($"Expected Win16 library {moduleName}, found {Name}.");
    }
}
