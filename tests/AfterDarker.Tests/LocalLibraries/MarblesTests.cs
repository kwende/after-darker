using AfterDarker.Runtime;

namespace AfterDarker.Tests.LocalLibraries;

/// <summary>Original AD20 initialization, drawing and cleanup. See docs/research/marbles.md for the original code sites.</summary>
[TestClass]
[TestCategory("LocalLibraries")]
public sealed class MarblesTests
{
    [TestMethod]
    public async Task FullBoardRequestsAnOrderlyRestart()
    {
        string root = Environment.GetEnvironmentVariable("AFTER_DARKER_WIN98")
            ?? throw new InvalidOperationException("Set AFTER_DARKER_WIN98 to the private collection.");
        var files = await AfterDarkLibrary.ReadFileAsync(Path.Combine(root, "AFTERDRK", "AD20", "MARBLES.AD"));
        using var session = SupportedModules.Open(files.Module, new(640, 480), libraries: files.Libraries);
        session.Initialize();
        session.Blank();
        int draws = 0;
        while (!session.RestartRequested && draws < 5_000)
        {
            session.DrawFrame();
            draws++;
        }
        // With the deterministic clock the first full board reaches the selector limit here.
        Assert.AreEqual(4_435, draws);
        Assert.IsTrue(session.RestartRequested);
        Assert.Throws<InvalidOperationException>(() => session.DrawFrame());
        session.Shutdown();
        var result = session.GetPlaybackResult();
        Assert.IsTrue(result.HasShutdownEvidence);
        Assert.AreEqual(0, result.GlobalHeap.LiveBlocks);
        Assert.AreEqual(result.GlobalHeap.Allocations, result.GlobalHeap.Frees);
    }

    [TestMethod]
    [DataRow(320, 240)]
    [DataRow(640, 480)]
    [DataRow(800, 600)]
    public async Task OriginalReadsTwoDosDateTimePairsThenDrawsAndShutsDown(int width, int height)
    {
        string root = Environment.GetEnvironmentVariable("AFTER_DARKER_WIN98")
            ?? throw new InvalidOperationException("Set AFTER_DARKER_WIN98 to the private collection.");
        var files = await AfterDarkLibrary.ReadFileAsync(Path.Combine(root, "AFTERDRK", "AD20", "MARBLES.AD"));
        Assert.AreEqual("Marbles", SupportedModules.Identify(files.Module));
        Assert.Throws<InvalidDataException>(() => SupportedModules.Open(files.Module, new(), libraries: [files.Libraries[0]]));
        using var session = (AfterDarkSession<BitmapModuleState>)SupportedModules.Open(files.Module,
            new((short)width, (short)height), libraries: files.Libraries);

        Assert.AreEqual((ushort)0, session.Initialize().StoredAx);
        var result = session.GetResult();
        Assert.AreEqual(0, result.OutstandingLocks);

        // Initialize checks the count after dependency startup. Skip the earlier DLLs' own requests.
        var visits = result.Interrupts.TakeLast(9).ToArray();
        Assert.IsTrue(visits.All(v => v.Number == 0x21));
        CollectionAssert.AreEqual(new[] { 0x30, 0x35, 0x25, 0x25, 0x25, 0x2A, 0x2C, 0x2A, 0x2C },
            visits.Select(v => v.BeforeInstruction.Ax >> 8).ToArray());
        // AL identifies a vector only for the get/set calls.
        CollectionAssert.AreEqual(new byte[] { 0x02, 0x02, 0x75, 0x3E },
            visits[1..5].Select(v => (byte)v.BeforeInstruction.Ax).ToArray());
        Assert.AreEqual(visits[5].BeforeInstruction.Pc, visits[7].BeforeInstruction.Pc);
        Assert.AreEqual(visits[6].BeforeInstruction.Pc, visits[8].BeforeInstruction.Pc);

        session.Blank();
        var board = session.CopyPixels();
        Assert.IsTrue(board.AsSpan().ContainsAnyExcept((byte)0));
        session.DrawFrame();
        var first = session.CopyPixels();
        Assert.IsFalse(board.AsSpan().SequenceEqual(first));
        for (int frame = 2; frame <= 10; frame++) session.DrawFrame();
        Assert.IsFalse(first.AsSpan().SequenceEqual(session.CopyPixels()));
        session.Shutdown();
        var playback = session.GetPlaybackResult();
        Assert.IsTrue(playback.HasShutdownEvidence);
        Assert.AreEqual(0, playback.OutstandingLocks);
        Assert.AreEqual(0, playback.GlobalHeap.LiveBlocks);
        Assert.AreEqual(4, playback.GlobalHeap.ModuleReleases);
        Assert.AreEqual(184L, playback.GlobalHeap.ModuleBytesReleased);
    }
}
