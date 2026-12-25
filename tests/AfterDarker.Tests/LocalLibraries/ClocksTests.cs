using AfterDarker.Core.Win16;
using AfterDarker.Runtime;
using AfterDarker.Tests.Fixtures;

namespace AfterDarker.Tests.LocalLibraries;

/// <summary>Watch the original hands on the clock bitmap, independently of the case moving across the display.</summary>
[TestClass]
[TestCategory("LocalLibraries")]
public sealed class ClocksTests
{
    [TestMethod]
    [DataRow(320, 240)]
    [DataRow(640, 480)]
    [DataRow(800, 600)]
    public async Task OriginalHandsFollowLocalTimeAndReleaseBothLibraries(int width, int height)
    {
        string root = Environment.GetEnvironmentVariable("AFTER_DARKER_WIN98")
            ?? throw new InvalidOperationException("Set AFTER_DARKER_WIN98 to the private collection.");
        var files = await AfterDarkLibrary.ReadFileAsync(Path.Combine(root, "AFTERDRK", "AD20", "CLOCKS.AD"));
        Assert.AreEqual("Clocks", SupportedModules.Identify(files.Module));
        Assert.Throws<InvalidDataException>(() => SupportedModules.Open(files.Module, new(), libraries: [files.Libraries[0]]));

        // Keep the AD_RSRC startup tick loop advancing independently of the scripted wall clock.
        var time = new ManualTimeProvider();
        var timing = SessionTiming.Live(time) with { Clock = new SteppingWin16Clock() };
        var calls = new List<Win16CallTrace>();
        using var session = (AfterDarkSession<BitmapModuleState>)SupportedModules.Open(files.Module,
            new((short)width, (short)height), timing, new() { ImportCompleted = calls.Add }, libraries: files.Libraries);
        session.Initialize();
        Assert.AreEqual(0u, calls.Single(c => c.Binding.Name == "AD_SND!ADWLOADSOUNDFILE").Returned);
        Assert.AreEqual((ushort)2, calls.Single(c => c.Binding.Name == "GDI!CreatePen (#61)").Arguments[1]);
        session.Blank();

        (int X, int Y)[] DrawHands()
        {
            calls.Clear();
            session.DrawFrame();
            var hands = calls.Where(c => c.Binding.Name == "GDI!LineTo (#19)")
                .Select(c => ((int)c.Arguments[1], (int)c.Arguments[2])).ToArray();
            Assert.AreEqual(3, hands.Length);
            Console.WriteLine($"{time.UtcNow:HH:mm:ss} {string.Join(", ", hands)}");
            return hands;
        }

        var initial = DrawHands(); // 12:34:56
        Assert.AreEqual((53, 29), initial[2]);
        var first = session.CopyPixels();
        Assert.IsTrue(first.AsSpan().ContainsAnyExcept((byte)0));
        time.Advance(TimeSpan.FromSeconds(5));
        var next = DrawHands(); // 12:35:01
        Assert.AreEqual((67, 26), next[2]);
        Assert.AreNotEqual(initial[1], next[1]);
        time.Advance(TimeSpan.FromSeconds(60));
        var later = DrawHands(); // 12:36:01
        Assert.AreEqual(next[2], later[2]);
        Assert.AreNotEqual(next[1], later[1]);
        Assert.IsFalse(first.AsSpan().SequenceEqual(session.CopyPixels()));

        time.UtcNow = new DateTimeOffset(1993, 6, 15, 23, 59, 59, TimeSpan.Zero);
        var before = DrawHands();
        time.Advance(TimeSpan.FromSeconds(1));
        var midnight = DrawHands();
        Assert.AreNotEqual(before[2], midnight[2]);
        Assert.IsTrue(midnight.All(hand => hand.X == 64 && hand.Y < 54));
        session.Shutdown();
        var result = session.GetPlaybackResult();
        Assert.IsTrue(result.HasShutdownEvidence);
        Assert.AreEqual(0, result.OutstandingLocks);
        Assert.AreEqual(0, result.GlobalHeap.LiveBlocks);
        Assert.AreEqual(4, result.GlobalHeap.ModuleReleases);
        Assert.AreEqual(184L, result.GlobalHeap.ModuleBytesReleased);
    }
}
