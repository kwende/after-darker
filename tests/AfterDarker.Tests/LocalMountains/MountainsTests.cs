using System.Diagnostics;
using AfterDarker.Core.Rendering;
using AfterDarker.Runtime;

namespace AfterDarker.Tests.LocalMountains;

/// <summary>Own-file checks for the production Mountains profile. See docs/testing.md.</summary>
[TestClass]
[TestCategory("LocalMountains")]
public sealed class MountainsTests
{
    private static string ModuleFile => Environment.GetEnvironmentVariable("AFTER_DARKER_MOUNTAINS")
        ?? throw new InvalidOperationException("Set AFTER_DARKER_MOUNTAINS to the AD20 module file.");

    [TestMethod]
    [DataRow(640, 480)]
    [DataRow(800, 600)]
    public void OriginalShowsStatusThenRegeneratesTerrain(int width, int height)
    {
        using var session = SupportedModules.Open(File.ReadAllBytes(ModuleFile), new((short)width, (short)height));
        Assert.AreEqual("Mountains", session.ModuleName);
        session.Initialize();
        session.Blank();
        byte[] previous = new byte[session.PixelByteCount], current = new byte[session.PixelByteCount];
        session.CopyPixelsTo(previous);
        byte[]? lastLandscape = null;
        long instructions = session.GetPlaybackResult().Instructions, peak = 0;
        int changes = 0, lastChange = 0, landscapes = 0, peakDraw = 0;
        for (int draw = 1; draw <= 3600; draw++)
        {
            session.DrawFrame();
            var result = session.GetPlaybackResult();
            long work = result.Instructions - instructions;
            if (work > peak) { peak = work; peakDraw = draw; }
            instructions = result.Instructions;
            session.CopyPixelsTo(current);
            if (!current.AsSpan().SequenceEqual(previous)) { changes++; lastChange = draw; }
            if (draw == 3)
            {
                Assert.AreEqual(1L, result.ImportCalls["GDI!TextOut (#33)"]);
                Assert.AreEqual(2, ColorCount(current));
                Capture("status", current);
            }
            if (draw - lastChange == 60 && ColorCount(current) > 8 && !current.AsSpan().SequenceEqual(lastLandscape))
            {
                lastLandscape = (byte[])current.Clone();
                landscapes++;
                Capture($"landscape-{landscapes}", current);
                Console.WriteLine($"Landscape {landscapes} settled on draw {lastChange}, {ColorCount(current)} colors.");
            }
            (current, previous) = (previous, current);
        }
        session.Shutdown();
        var closed = session.GetPlaybackResult();
        Console.WriteLine($"{width}x{height} produced {changes} changes, peak {peak} instructions on draw {peakDraw}.");
        VerifyShutdown(closed);
        Assert.AreEqual(3600L, closed.ImportCalls["USER!GetAsyncKeyState (#249)"]);
        Assert.AreEqual(2724L, closed.ImportCalls["GDI!SetPolyFillMode (#6)"]);
        Assert.AreEqual(1348L, closed.ImportCalls["GDI!Polygon (#36)"]);
        Assert.IsTrue(landscapes >= 2);
        Assert.IsTrue(peak <= new MountainsProfile().InstructionLimit);

        void Capture(string name, byte[] frame)
        {
            if (Environment.GetEnvironmentVariable("AFTER_DARKER_MOUNTAINS_CAPTURE") is not { } directory) return;
            Directory.CreateDirectory(directory);
            using var output = File.Create(Path.Combine(directory, $"{width}x{height}-{name}.png"));
            PngWriter.Write(output, width, height, frame);
        }
    }

    [TestMethod]
    public async Task LiveWorkerPresentsDifferentLandscapesAndStopsCleanly()
    {
        var identity = SupportedModules.FindByHash(SupportedModules.MountainsSha256)!;
        await using var player = new AfterDarkPlayer(new(identity, ModuleFile));
        var pixels = new byte[640 * 480 * 3];
        byte[]? previous = null;
        var clock = Stopwatch.StartNew();
        TimeSpan lastChange = TimeSpan.Zero;
        bool sampled = false;
        long draw = 0, changes = 0;
        int landscapes = 0;
        while (clock.Elapsed < TimeSpan.FromMinutes(3))
        {
            if (player.Completion.IsCompleted)
            {
                await player.Completion;
                Assert.Fail("Worker ended before stop.");
            }
            if (player.Frames.TryCopyTo(pixels, out var info) && info!.ChangedFrames != changes)
            {
                draw = info.DrawCalls;
                changes = info.ChangedFrames;
                lastChange = clock.Elapsed;
                sampled = false;
            }
            // Sample once per settled image, excluding text alone and blank transitions.
            if (!sampled && clock.Elapsed - lastChange >= TimeSpan.FromSeconds(1))
            {
                sampled = true;
                if (ColorCount(pixels) > 8 && !pixels.AsSpan().SequenceEqual(previous))
                {
                    previous = (byte[])pixels.Clone();
                    landscapes++;
                    Console.WriteLine($"Landscape {landscapes} at {lastChange}, draw {draw}, change {changes}.");
                }
            }
            await Task.Delay(16);
        }
        long stop = Stopwatch.GetTimestamp();
        await player.StopAsync();
        Console.WriteLine($"Stop {Stopwatch.GetElapsedTime(stop).TotalMilliseconds:F1} ms.");
        VerifyShutdown(await player.Completion);
        Assert.IsTrue(landscapes >= 2, "Expected the guest to regenerate the landscape.");
    }

    private static int ColorCount(byte[] pixels)
    {
        var colors = new HashSet<int>();
        for (int i = 0; i < pixels.Length; i += 3)
            colors.Add(pixels[i] << 16 | pixels[i + 1] << 8 | pixels[i + 2]);
        return colors.Count;
    }

    private static void VerifyShutdown(PlaybackResult closed)
    {
        Assert.IsTrue(closed.HasShutdownEvidence);
        Assert.AreEqual((ushort)0, closed.Phases[^2].StoredAx);
        Assert.AreEqual(0, closed.OutstandingLocks + closed.LiveRegions + closed.LivePens +
            closed.LiveBrushes + closed.LiveBitmaps + closed.LiveMemoryDcs + closed.GlobalHeap.LiveBlocks);
        Assert.IsNotNull(closed.LocalHeap);
        Assert.AreEqual(0, closed.LocalHeap.Allocations.Count);
        Assert.AreEqual(1L, closed.ImportCalls["GDI!TextOut (#33)"]);
        long polygons = closed.ImportCalls["GDI!Polygon (#36)"];
        Console.WriteLine($"{polygons} polygons, {closed.ImportCalls["USER!GetAsyncKeyState (#249)"]} polls.");
        Assert.IsTrue(polygons > 0);
        // S2:2755 sets WINDING before conditional geometry. There is no fixed ratio to Polygon.
        Assert.IsTrue(closed.ImportCalls["GDI!SetPolyFillMode (#6)"] > 0);
    }
}
