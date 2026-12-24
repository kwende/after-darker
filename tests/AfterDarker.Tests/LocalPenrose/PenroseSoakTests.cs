using System.Diagnostics;
using AfterDarker.Runtime;

namespace AfterDarker.Tests.LocalPenrose;

/// <summary>Long, bounded production-profile exercise. See docs/testing.md for the local inputs.</summary>
[TestClass]
[TestCategory("PenroseSoak")]
public sealed class PenroseSoakTests
{
    [TestMethod]
    public async Task FullRotationUsesTheLiveWorkerAndStopsCleanly()
    {
        var path = Environment.GetEnvironmentVariable("AFTER_DARKER_PENROSE")
            ?? throw new InvalidOperationException("Set AFTER_DARKER_PENROSE to the AD20 module file.");
        var identity = SupportedModules.FindByHash(SupportedModules.PenroseSha256)!;
        await using var player = new AfterDarkPlayer(new(identity, path));
        var pixels = new byte[640 * 480 * 3];
        var start = Stopwatch.StartNew();
        long lastChange = 0, lastDraw = 0;
        int samples = 0;
        TimeSpan? firstImage = null;
        while (start.Elapsed < TimeSpan.FromMinutes(7))
        {
            if (player.Completion.IsCompleted)
            {
                await player.Completion;
                Assert.Fail("Playback ended before stop.");
            }
            if (player.Frames.TryCopyTo(pixels, out var info) && info!.ChangedFrames > 0)
            {
                firstImage ??= start.Elapsed;
                lastChange = info.ChangedFrames;
                lastDraw = info.DrawCalls;
                samples++;
            }
            await Task.Delay(16);
        }
        long stopping = Stopwatch.GetTimestamp();
        await player.StopAsync();
        var elapsed = Stopwatch.GetElapsedTime(stopping);
        var closed = await player.Completion;
        Console.WriteLine($"Live: first change {firstImage}, {samples} received, " +
            $"last change {lastChange} at draw {lastDraw}, stop {elapsed.TotalMilliseconds:F1} ms, {closed.GlobalHeap}.");
        Assert.IsTrue(samples > 100);
        Assert.IsTrue(lastDraw > 400, "The live worker must get through several layouts.");
        Assert.IsTrue(closed.HasShutdownEvidence);
        Assert.AreEqual(closed.GlobalHeap.Allocations, closed.GlobalHeap.Frees);
        Assert.AreEqual(0, closed.OutstandingLocks + closed.LiveRegions + closed.LivePens +
            closed.LiveBrushes + closed.GlobalHeap.LiveBlocks);
    }

    [TestMethod]
    [DataRow(640, 480, 12000)]
    [DataRow(800, 600, 6000)]
    public void RepeatedLayoutsReturnControlAndReleaseEverything(int width, int height, int draws)
    {
        var path = Environment.GetEnvironmentVariable("AFTER_DARKER_PENROSE")
            ?? throw new InvalidOperationException("Set AFTER_DARKER_PENROSE to the AD20 module file.");
        using var session = SupportedModules.Open(File.ReadAllBytes(path), new((short)width, (short)height));
        Assert.AreEqual("Penrose", session.ModuleName);
        session.Initialize();
        session.Blank();
        var previous = new byte[session.PixelByteCount];
        var current = new byte[session.PixelByteCount];
        session.CopyPixelsTo(previous);
        long instructions = session.GetPlaybackResult().Instructions;
        long peak = 0;
        int peakDraw = 0, changes = 0, overTwoMillion = 0;
        TimeSpan slowest = TimeSpan.Zero;
        for (int draw = 1; draw <= draws; draw++)
        {
            long start = Stopwatch.GetTimestamp();
            try { session.DrawFrame(); }
            catch (Exception error) { throw new InvalidOperationException($"Draw {draw} at {width}×{height} failed.", error); }
            TimeSpan elapsed = Stopwatch.GetElapsedTime(start);
            if (elapsed > slowest) slowest = elapsed;
            long total = session.GetPlaybackResult().Instructions;
            long work = total - instructions;
            if (work > peak) { peak = work; peakDraw = draw; }
            if (work > 2_000_000) overTwoMillion++;
            instructions = total;
            session.CopyPixelsTo(current);
            if (!current.AsSpan().SequenceEqual(previous)) changes++;
            (previous, current) = (current, previous);
        }
        session.Shutdown();
        var closed = session.GetPlaybackResult();
        Console.WriteLine($"{width}x{height}: {changes}/{draws} changed, peak {peak} at {peakDraw}, " +
            $"{overTwoMillion} draws over 2M, slowest {slowest.TotalMilliseconds:F1} ms, " +
            $"{closed.GlobalHeap}, peak regions {closed.PeakRegions}.");
        Assert.IsTrue(changes > draws / 10);
        Assert.IsTrue(overTwoMillion > 0);
        Assert.IsTrue(peak <= new PenroseProfile().InstructionLimit);
        Assert.IsTrue(closed.HasShutdownEvidence);
        Assert.AreEqual(0, closed.OutstandingLocks + closed.LiveRegions + closed.LiveBrushes + closed.LivePens);
        Assert.AreEqual(0, closed.GlobalHeap.LiveBlocks);
        Assert.AreEqual(closed.GlobalHeap.Allocations, closed.GlobalHeap.Frees);
    }
}
