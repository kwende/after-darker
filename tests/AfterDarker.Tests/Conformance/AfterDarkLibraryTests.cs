using AfterDarker.Runtime;

namespace AfterDarker.Tests.Conformance;

[TestClass]
public sealed class AfterDarkLibraryTests
{
    [TestMethod]
    public void CatalogHasUniqueStableIdentitiesAndHashes()
    {
        var catalog = SupportedModules.Artifacts;
        Assert.IsTrue(catalog.Count > 0);
        CollectionAssert.AreEquivalent(new[] { "aquatic-realm", "clocks", "globe", "marbles" },
            catalog.Where(a => a.RequiredLibraries.Count > 0).Select(a => a.Id).ToArray());
        Assert.AreEqual(catalog.Count, catalog.Select(item => item.Id).Distinct().Count());
        Assert.AreEqual(catalog.Count, catalog.Select(item => item.Sha256).Distinct().Count());
        foreach (var item in catalog) Assert.AreEqual(item, SupportedModules.FindByHash(item.Sha256.ToLowerInvariant()));
    }

    [TestMethod]
    [DataRow("aquatic-realm")]
    [DataRow("clocks")]
    [DataRow("marbles")]
    public void ResourceLibraryClientsRequireBothKnownHelpersAndAConstrainedSurface(string id)
    {
        BitmapModuleProfile profile = id switch
        {
            "aquatic-realm" => new AquaticRealmProfile(),
            "clocks" => new ClocksProfile(),
            "marbles" => new MarblesProfile(),
            _ => throw new ArgumentOutOfRangeException(nameof(id))
        };
        var identity = SupportedModules.FindByHash(profile.Sha256)!;
        Assert.AreEqual(id, identity.Id);
        CollectionAssert.AreEquivalent(new[] { GuestLibrary.AfterDarkResourcesSha256, GuestLibrary.Win87EmSha256 },
            identity.RequiredLibraries.Select(lib => lib.Sha256).ToArray());
        Assert.AreEqual(profile.Name, identity.DisplayName);
        profile.ValidateOptions(new(320, 240));
        profile.ValidateOptions(new(800, 600));
        Assert.Throws<ArgumentOutOfRangeException>(() => profile.ValidateOptions(new(319, 240)));
        Assert.Throws<ArgumentOutOfRangeException>(() => profile.ValidateOptions(new(640, 601)));
    }

    [TestMethod]
    public async Task MissingFolderLeavesNativeCollectionUsable()
    {
        var result = await AfterDarkLibrary.DiscoverAsync(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString()));
        Assert.AreEqual(0, result.Artifacts.Count);
        Assert.IsTrue(result.Diagnostics.Count > 0);
    }

    [TestMethod]
    public async Task FamiliarFilenameDoesNotGrantSupportAndReplacementIsRejected()
    {
        string directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(directory);
        string path = Path.Combine(directory, "SPHERES.AD");
        try
        {
            await File.WriteAllBytesAsync(path, [0x4D, 0x5A, 0]);
            var discovery = await AfterDarkLibrary.DiscoverAsync(directory);
            Assert.AreEqual(0, discovery.Artifacts.Count);
            Assert.IsTrue(discovery.Diagnostics.Single().Contains("Unsupported revision"));
            var expected = SupportedModules.FindByHash(SupportedModules.SpheresSha256)!;
            Assert.ThrowsExactly<InvalidDataException>(() => AfterDarkLibrary.ReadVerified(new(expected, path)));
        }
        finally { File.Delete(path); Directory.Delete(directory); }
    }
}
