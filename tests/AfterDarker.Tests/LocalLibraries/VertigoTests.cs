using AfterDarker.Core.Win16;
using AfterDarker.Runtime;

namespace AfterDarker.Tests.LocalLibraries;

/// <summary>Exercise the original's drawing and animation phases independently of host presentation.</summary>
[TestClass]
[TestCategory("LocalLibraries")]
public sealed class VertigoTests
{
    [TestMethod]
    [DataRow(320, 240, 210)]
    [DataRow(640, 480, 11000)]
    [DataRow(800, 600, 210)]
    public async Task OriginalCyclesPaintedPixelsAndRetiresItsLastPaletteBuffer(int width, int height, int draws)
    {
        var root = Environment.GetEnvironmentVariable("AFTER_DARKER_WIN98")
            ?? throw new InvalidOperationException("Set AFTER_DARKER_WIN98 to the private collection.");
        var file = await File.ReadAllBytesAsync(Path.Combine(root, "AFTERDRK", "AD20", "VERTIGO.AD"));
        Assert.AreEqual("Vertigo", SupportedModules.Identify(file));
        var calls = new List<Win16CallTrace>();
        using var session = SupportedModules.Open(file, new((short)width, (short)height),
            diagnostics: new() { ImportCompleted = calls.Add });
        session.Initialize();
        session.Blank();
        var before = new byte[session.PixelByteCount];
        var after = new byte[before.Length];
        bool verifiedCycle = false;
        for (int i = 0; i < draws; i++)
        {
            calls.Clear();
            session.DrawFrame();
            if (verifiedCycle) continue;
            session.CopyPixelsTo(after);
            if (calls.Any(c => c.Binding.Name == "GDI!AnimatePalette (#367)"))
            {
                var gdi = calls.Single(c => c.Binding.Name.StartsWith("GDI!", StringComparison.Ordinal));
                Assert.AreEqual(235, (int)gdi.Arguments[2]);
                Assert.IsTrue(before.AsSpan().ContainsAnyExcept((byte)0));
                Assert.IsFalse(before.AsSpan().SequenceEqual(after), "Changing a palette alone must recolor visible pixels.");
                verifiedCycle = true;
            }
            (before, after) = (after, before);
        }
        Assert.IsTrue(verifiedCycle);
        calls.Clear();
        session.Shutdown();
        var result = session.GetPlaybackResult();
        Assert.IsTrue(result.HasShutdownEvidence);
        Assert.AreEqual(0, result.OutstandingLocks);
        Assert.AreEqual(0, result.GuestLibraries.Count);
        Assert.AreEqual(0, result.LivePalettes + result.LiveBrushes + result.LivePens);
        Assert.AreEqual(0, result.LocalHeap!.Allocations.Count);
        Assert.AreEqual(948, result.LocalHeap.ReleasedAtUnload!.RequestedBytes);
        Assert.AreEqual(1, calls.Count(c => c.Binding.Name == "KERNEL!LocalFree (#7)"));
        Assert.AreEqual(1, calls.Count(c => c.Binding.Name == "KERNEL!LocalAlloc (#5)"));
        if (draws >= 11000)
        {
            Assert.IsTrue(result.ImportCalls["GDI!Ellipse (#24)"] > 0);
            Assert.IsTrue(result.ImportCalls["GDI!Pie (#26)"] > 0);
            Assert.IsTrue(result.ImportCalls["GDI!Rectangle (#27)"] > 0);
        }
    }
}
