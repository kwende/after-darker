using System.Security.Cryptography;
using AfterDarker.Core.Win16;
using AfterDarker.Runtime;

namespace AfterDarker.Tests.LocalLibraries;

/// <summary>Run the unmodified GLOBE, including its own map reader and projection loop.</summary>
[TestClass]
[TestCategory("LocalLibraries")]
public sealed class GlobeTests
{
    private static string Collection => Environment.GetEnvironmentVariable("AFTER_DARKER_WIN98")
        ?? throw new InvalidOperationException("Set AFTER_DARKER_WIN98 to the private collection.");

    [TestMethod]
    public async Task GlobeRequiresTheOriginalExternalBitmapAndRechecksItAtPlayback()
    {
        using var folder = new TemporaryCollection();
        var files = await AfterDarkLibrary.ReadFileAsync(Path.Combine(Collection, "AFTERDRK", "AD20", "GLOBE.AD"));
        folder.Add("Globe.ad", files.Module);
        foreach (var lib in files.Libraries) folder.Add(lib.Name + ".DLL", lib.File);
        var missing = await AfterDarkLibrary.DiscoverAsync(folder.Path);
        Assert.AreEqual(0, missing.Artifacts.Count);
        StringAssert.Contains(missing.Diagnostics.Single(), "EARTH.BMP");
        Assert.Throws<InvalidDataException>(() => SupportedModules.Open(files.Module, new(), libraries: files.Libraries));

        folder.Add("Earth.bmp", files.Bitmap!);
        var artifact = (await AfterDarkLibrary.DiscoverAsync(folder.Path)).Artifacts.Single();
        Assert.AreEqual("globe", artifact.Identity.Id);
        CollectionAssert.AreEqual(files.Bitmap!, AfterDarkLibrary.ReadForPlayback(artifact).Bitmap!);
        byte[] changed = files.Bitmap!.ToArray();
        changed[^1] ^= 1;
        folder.Add("Earth.bmp", changed);
        Assert.Throws<InvalidDataException>(() => AfterDarkLibrary.ReadForPlayback(artifact));
        Assert.Throws<InvalidDataException>(() => SupportedModules.Open(files.Module, new(), libraries: files.Libraries, bitmap: changed));
        Assert.AreEqual(0, (await AfterDarkLibrary.DiscoverAsync(folder.Path)).Artifacts.Count);
    }

    [TestMethod]
    [DataRow(320, 240, 3)]
    [DataRow(640, 480, 181)]
    [DataRow(800, 600, 3)]
    public async Task OriginalReadsMapProjectsEarthAndReleasesItsBuffers(int width, int height, int frames)
    {
        var files = await AfterDarkLibrary.ReadFileAsync(Path.Combine(Collection, "AFTERDRK", "AD20", "GLOBE.AD"));
        var calls = new List<Win16CallTrace>();
        using var session = SupportedModules.Open(files.Module, new((short)width, (short)height),
            diagnostics: new() { ImportCompleted = calls.Add }, libraries: files.Libraries, bitmap: files.Bitmap);
        session.Initialize();
        session.Blank();
        CollectionAssert.AreEqual(new uint[] { 14, 40, 64, 25584 },
            calls.Where(c => c.Binding.Name == "KERNEL!_lread (#82)").Select(c => c.Returned).ToArray());
        var resize = calls.Single(c => c.Binding.Name == "KERNEL!GlobalReAlloc (#16)");
        Assert.AreEqual(12584, (int)resize.Arguments[2]); // 104 header/table bytes plus 156 padded 80-byte rows.
        Assert.AreEqual((uint)resize.Arguments[0], resize.Returned);
        Assert.AreEqual(0u, calls.Single(c => c.Binding.Name == "KERNEL!_lclose (#81)").Returned);

        var pixels = new byte[session.PixelByteCount];
        var disk = new byte[156 * 156 * 3];
        var faces = new HashSet<string>();
        string? first = null;
        for (int i = 0; i < frames; i++)
        {
            calls.Clear();
            session.DrawFrame();
            var blit = calls.Single(c => c.Binding.Name == "GDI!BitBlt (#34)").Arguments;
            Assert.AreEqual((ushort)156, blit[3]);
            Assert.AreEqual((ushort)156, blit[4]);
            session.CopyPixelsTo(pixels);
            for (int y = 0; y < 156; y++)
                Array.Copy(pixels, ((blit[2] + y) * width + blit[1]) * 3, disk, y * 156 * 3, 156 * 3);
            string hash = Convert.ToHexString(SHA256.HashData(disk));
            first ??= hash;
            if (i == 180) Assert.AreEqual(first, hash, "The map must repeat after a full turn.");
            else Assert.IsTrue(faces.Add(hash), $"The face repeated early at draw {i + 1}.");
        }
        Assert.AreEqual("DF673770A78A06800D41CD649229EFECC7B7C7896F3868E91D63A5287B360849", first);
        session.Shutdown();
        var result = session.GetPlaybackResult();
        Assert.IsTrue(result.HasShutdownEvidence);
        Assert.AreEqual(0, result.OutstandingLocks);
        Assert.AreEqual(0, result.GlobalHeap.LiveBlocks);
        Assert.AreEqual(184L, result.GlobalHeap.ModuleBytesReleased);
        Console.WriteLine($"{frames} draws, {faces.Count} distinct projections and {result.GlobalHeap}.");
    }

    private sealed class TemporaryCollection : IDisposable
    {
        public string Path { get; } = Directory.CreateTempSubdirectory("globe-discovery-").FullName;
        public void Add(string name, byte[] bytes) => File.WriteAllBytes(System.IO.Path.Combine(Path, name), bytes);
        public void Dispose()
        {
            foreach (string file in Directory.EnumerateFiles(Path)) File.Delete(file);
            Directory.Delete(Path);
        }
    }
}
