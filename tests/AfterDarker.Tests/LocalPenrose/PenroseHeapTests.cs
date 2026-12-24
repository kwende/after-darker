using System.Diagnostics;
using AfterDarker.Core.Rendering;
using AfterDarker.Runtime;

namespace AfterDarker.Tests.LocalPenrose;

/// <summary>Private AD20 input through the production Penrose profile.</summary>
[TestClass]
[TestCategory("LocalPenrose")]
public sealed class PenroseHeapTests
{
    private static byte[] ReadModule() => File.ReadAllBytes(
        Environment.GetEnvironmentVariable("AFTER_DARKER_PENROSE")
        ?? throw new InvalidOperationException("Set AFTER_DARKER_PENROSE to the AD20 module file."));

    private static AfterDarkSession<BitmapModuleState> Start(int width, int height, ushort tile = 5) =>
        new(ReadModule(), new PenroseProfile(tile), new((short)width, (short)height));

    [TestMethod]
    public async Task StopInsideLayoutLetsTheGuestReturnBeforeCleanup()
    {
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        int allocations = 0;
        var latency = new Stopwatch();
        var diagnostics = new DiagnosticOptions
        {
            ImportCompleted = call =>
            {
                if (call.Phase != "DRAWFRAME" || call.Binding.Name != "KERNEL!GlobalAlloc (#15)") return;
                // Draw 125 makes allocations 652..948 and exceeded the old instruction limit.
                if (++allocations == 750)
                {
                    latency.Start();
                    stop.Cancel();
                }
            }
        };
        var closed = await AfterDarkPlayback.RunAsync(ReadModule(), new(), new(640 * 480 * 3), stop.Token,
            diagnostics, SessionTiming.Deterministic());
        Console.WriteLine($"Stop at allocation 750, draw reached {allocations}, cleanup finished in {latency.Elapsed.TotalMilliseconds:F1} ms.");
        Assert.AreEqual(948, allocations);
        Assert.AreEqual(125, closed.Phases.Count(phase => phase.Name == "DRAWFRAME"));
        Assert.IsTrue(closed.Phases is [.., { Name: "DRAWFRAME" }, { Name: "CLOSE" }, { Name: "WEP" }]);
        Assert.IsTrue(closed.HasShutdownEvidence);
        Assert.AreEqual(0, closed.OutstandingLocks + closed.LiveRegions + closed.LivePens + closed.LiveBrushes);
        Assert.AreEqual(0, closed.GlobalHeap.LiveBlocks);
        Assert.AreEqual(closed.GlobalHeap.Allocations, closed.GlobalHeap.Frees);
    }

    [TestMethod]
    [DataRow(320, 240, 1, 1, 1, 1)]
    [DataRow(320, 240, 10, 522, 107, 63)]
    [DataRow(640, 480, 10, 651, 183, 113)]
    [DataRow(800, 600, 10, 719, 222, 143)]
    public void OriginalCodeAllocatesAndReleases(int width, int height, int draws, int allocations, int peak, int live)
    {
        using var session = Start(width, height);
        session.Initialize();
        session.Blank();
        for (int i = 0; i < draws; i++) session.DrawFrame();
        var active = session.GetPlaybackResult().GlobalHeap;
        Assert.AreEqual((long)allocations, active.Allocations);
        Assert.AreEqual((long)(allocations - live), active.Frees);
        Assert.AreEqual(live, active.LiveBlocks);
        Assert.AreEqual(peak, active.PeakBlocks);
        Assert.AreEqual(peak * 60, active.PeakBytes);
        Assert.AreEqual(live * 60, active.LiveBytes);

        session.Shutdown();
        var closed = session.GetPlaybackResult();
        Assert.IsTrue(closed.HasShutdownEvidence);
        Assert.AreEqual(0, closed.OutstandingLocks);
        Assert.AreEqual(active with { Frees = allocations, LiveBlocks = 0, LiveBytes = 0 }, closed.GlobalHeap);
        Assert.AreEqual((long)allocations, closed.ImportCalls["KERNEL!GlobalUnWire (#112)"]);
    }

    [TestMethod]
    [DataRow(320, 240, 0, 100, 17)]
    [DataRow(320, 240, 1, 100, 17)]
    [DataRow(320, 240, 2, 100, 17)]
    [DataRow(320, 240, 3, 100, 17)]
    [DataRow(320, 240, 4, 100, 17)]
    [DataRow(320, 240, 5, 1200, 17)]
    [DataRow(640, 480, 5, 1200, 15)]
    [DataRow(800, 600, 5, 1200, 16)]
    public void OriginalTilesReachTheSurfaceAndClose(int width, int height, int tile, int draws, int firstChange)
    {
        using var session = Start(width, height, (ushort)tile);
        session.Initialize();
        session.Blank();
        var last = session.CopyPixels();
        var current = new byte[last.Length];
        int changes = 0;
        for (int draw = 1; draw <= draws; draw++)
        {
            session.DrawFrame();
            session.CopyPixelsTo(current);
            if (!last.AsSpan().SequenceEqual(current))
            {
                if (changes == 0) Assert.AreEqual(firstChange, draw);
                changes++;
            }
            if ((draw == firstChange || draw % 25 == 0) &&
                Environment.GetEnvironmentVariable("AFTER_DARKER_PENROSE_CAPTURE") is string folder)
            {
                Directory.CreateDirectory(folder);
                using var file = File.Create(Path.Combine(folder, $"tile-{tile}-{width}x{height}-{draw:D4}.png"));
                PngWriter.Write(file, width, height, current);
            }
            (last, current) = (current, last);
        }
        Assert.IsTrue(changes >= 10);
        Assert.IsTrue(Enumerable.Range(0, last.Length / 3).Any(i =>
            last[i * 3] != last[i * 3 + 1] || last[i * 3] != last[i * 3 + 2]));
        session.Shutdown();
        var closed = session.GetPlaybackResult();
        Assert.IsTrue(closed.HasShutdownEvidence);
        Assert.AreEqual(0, closed.OutstandingLocks);
        Assert.AreEqual(0, closed.LiveRegions + closed.LivePens + closed.LiveBrushes);
        Assert.AreEqual(0, closed.GlobalHeap.LiveBlocks);
        Assert.AreEqual(closed.GlobalHeap.Allocations, closed.GlobalHeap.Frees);
        Assert.IsTrue(closed.ImportCalls["GDI!CreatePolygonRgn (#63)"] > 0);
        Assert.IsTrue(closed.ImportCalls["GDI!FillRgn (#40)"] > 0);
        if (width == 320 && draws == 1200)
        {
            Assert.AreEqual(498, changes);
            Assert.AreEqual(1453L, closed.ImportCalls["GDI!CreatePolygonRgn (#63)"]);
            Assert.AreEqual(2477L, closed.GlobalHeap.Allocations);
        }
    }
}
