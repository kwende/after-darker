using AfterDarker.Core.Rendering;
using AfterDarker.Runtime;

namespace AfterDarker.Tests.LocalFive;

[TestClass]
[TestCategory("LocalFive")]
public sealed class OriginalsTests
{
    private static async Task<byte[]> ReadAsync(string name)
    {
        string directory = Environment.GetEnvironmentVariable("AFTER_DARKER_MODULE_DIRECTORY")
            ?? throw new InvalidOperationException("Set AFTER_DARKER_MODULE_DIRECTORY to the collection root.");
        var library = await AfterDarkLibrary.DiscoverAsync(directory);
        var artifact = library.Artifacts.Single(a => a.Identity.DisplayName == name);
        return AfterDarkLibrary.ReadVerified(artifact);
    }

    [TestMethod]
    public async Task StopDuringShootingStar()
    {
        using var session = SupportedModules.Open(await ReadAsync("Starry Night"), new());
        session.Initialize();
        session.Blank();
        for (int i = 1; i <= 59; i++) session.DrawFrame();
        const string blit = "GDI!BitBlt (#34)";
        Assert.IsFalse(session.GetPlaybackResult().ImportCalls.ContainsKey(blit));
        session.DrawFrame();
        Assert.IsTrue(session.GetPlaybackResult().ImportCalls[blit] > 0);
        session.Shutdown();
        var result = session.GetPlaybackResult();
        Assert.IsTrue(result.HasShutdownEvidence);
        Assert.IsNull(result.LocalHeap);
        Assert.AreEqual((ushort)0xF000, result.Phases[^1].Registers.Sp);
        Assert.AreEqual((ushort)0x28, result.Phases[^1].Registers.Ss);
        Assert.AreEqual(0, result.LiveBitmaps + result.LiveMemoryDcs);
    }

    [TestMethod]
    public async Task DifferentSkylineConsumesDifferentRandomNumbersBeforeTheSpriteDecision()
    {
        using var session = new AfterDarkSession<StarryNightState>(await ReadAsync("Starry Night"),
            new StarryNightProfile(buildings: 40), instructionLimit: 200_000);
        session.Initialize();
        session.Blank();
        for (int i = 0; i < 600; i++) session.DrawFrame();
        session.Shutdown();
        var result = session.GetPlaybackResult();
        Assert.IsFalse(result.ImportCalls.ContainsKey("GDI!BitBlt (#34)"));
        Assert.AreEqual(1L, result.ImportCalls["GDI!GetObject (#82)"]);
        Assert.IsTrue(result.HasShutdownEvidence);
    }

    [TestMethod]
    public async Task LongDrainKeepsChangingAfterTheInitialImageBreaksUp()
    {
        using var session = SupportedModules.Open(await ReadAsync("Down the Drain"), new());
        session.Initialize();
        session.Blank();
        byte[] current = new byte[session.PixelByteCount];
        byte[] previous = new byte[session.PixelByteCount];
        for (int draw = 1; draw <= 12000; draw++)
        {
            session.DrawFrame();
            if (draw % 500 == 0)
            {
                session.CopyPixelsTo(current);
                Assert.IsTrue(current.Any(c => c != 0), $"Black image at draw {draw}.");
                Assert.IsFalse(current.AsSpan().SequenceEqual(previous), $"Stalled at draw {draw}.");
                current.CopyTo(previous, 0);
            }
        }
        session.Shutdown();
        Assert.IsTrue(session.GetPlaybackResult().HasShutdownEvidence);
    }

    [TestMethod]
    [DataRow("Wrap Around", 599, 583, "GDI!LineTo (#19)", 5830)]
    [DataRow("Rose", 597, 600, "GDI!SetPixel (#31)", 14400)]
    [DataRow("Down the Drain", 549, 600, "GDI!CombineRgn (#47)", 575)]
    [DataRow("Warp", 600, 600, "GDI!CreateSolidBrush (#66)", 8977)]
    [DataRow("Starry Night", 595, 600, "GDI!BitBlt (#34)", 68)]
    public async Task OriginalColorAndShutdown(string name, int changes, int colors, string import, int calls)
    {
        byte[] file = await ReadAsync(name);
        using var session = SupportedModules.Open(file, new());
        session.Initialize();
        var startup = session.GetPlaybackResult();
        Assert.AreEqual(name == "Warp", startup.Phases.Any(p => p.Name == "MODULESELECTED"));
        Assert.AreEqual(name != "Starry Night", startup.Phases.Any(p => p.Name == "DLL startup"));
        session.Blank();
        byte[] previous = new byte[session.PixelByteCount], current = new byte[session.PixelByteCount];
        session.CopyPixelsTo(previous);
        int changed = 0, colored = 0;
        for (int draw = 1; draw <= 600; draw++)
        {
            session.DrawFrame();
            session.CopyPixelsTo(current);
            if (!current.AsSpan().SequenceEqual(previous)) changed++;
            for (int i = 0; i < current.Length; i += 3)
                if (current[i] != current[i + 1] || current[i] != current[i + 2]) { colored++; break; }
            if ((draw == 1 || draw % 100 == 0) && Environment.GetEnvironmentVariable("AFTER_DARKER_FIVE_CAPTURE") is string folder)
            {
                Directory.CreateDirectory(folder);
                using var output = File.Create(Path.Combine(folder, $"{name}-{draw:D4}.png"));
                PngWriter.Write(output, 640, 480, current);
            }
            (previous, current) = (current, previous);
        }
        session.Shutdown();
        var result = session.GetPlaybackResult();
        Assert.IsTrue(result.HasShutdownEvidence);
        Assert.AreEqual(name != "Starry Night", result.RequiresWep);
        Assert.AreEqual((ushort)0, result.Phases.Single(p => p.Name == "CLOSE").StoredAx);
        Assert.AreEqual(0, result.OutstandingLocks + result.LivePens + result.LiveBrushes + result.LiveRegions +
            result.LiveBitmaps + result.LiveMemoryDcs + result.BitmapBytes);
        Assert.AreEqual(changes, changed);
        Assert.AreEqual(colors, colored);
        Assert.AreEqual((long)calls, result.ImportCalls[import]);
        file[^1] ^= 1;
        Assert.Throws<NotSupportedException>(() => SupportedModules.Identify(file));
    }
}
