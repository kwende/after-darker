using AfterDarker.Runtime;

namespace AfterDarker.Tests.Unit;

/// <summary>Keep one guest at a time, one image sequence and an interruptible worker across RESTART_ME.</summary>
[TestClass]
public sealed class AfterDarkRestartTests
{
    [TestMethod]
    public async Task ReplacementStartsAfterDisposalAndContinuesTheFrameSequence()
    {
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var events = new List<string>();
        var frames = new LatestFrameMailbox(3);
        int opened = 0;
        IAnimationSession Open() => new Board(++opened, events, stop, restartAt: 2);
        var result = await AfterDarkPlayback.PlaySessionsAsync(Open, frames, stop.Token);
        CollectionAssert.AreEqual(new[] { "init 1", "blank 1", "close 1", "dispose 1",
            "init 2", "blank 2", "close 2", "dispose 2" }, events);
        Assert.AreEqual(1L, result.CompletedRestarts);
        byte[] pixels = new byte[3];
        Assert.IsTrue(frames.TryCopyTo(pixels, out var frame));
        Assert.AreEqual(3L, frame!.DrawCalls);
        Assert.AreEqual(2L, frame.ChangedFrames);
        Assert.AreEqual((byte)2, pixels[0]);
    }

    [TestMethod]
    public async Task StopDuringRestartCleanupDoesNotOpenAnotherGuest()
    {
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var events = new List<string>();
        var result = await AfterDarkPlayback.PlaySessionsAsync(
            () => new Board(1, events, stop, restartAt: 2, cancelOnClose: true), new(3), stop.Token);
        CollectionAssert.AreEqual(new[] { "init 1", "blank 1", "close 1", "dispose 1" }, events);
        Assert.AreEqual(0L, result.CompletedRestarts);
    }

    [TestMethod]
    public async Task ImmediateRestartIsBoundedAndStillClosesTheGuest()
    {
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var events = new List<string>();
        await Assert.ThrowsAsync<InvalidOperationException>(() => AfterDarkPlayback.PlaySessionsAsync(
            () => new Board(1, events, stop, restartAt: 1), new(3), stop.Token));
        CollectionAssert.AreEqual(new[] { "init 1", "blank 1", "close 1", "dispose 1" }, events);
    }

    private sealed class Board(int number, List<string> events, CancellationTokenSource stop,
        int restartAt, bool cancelOnClose = false) : IAnimationSession
    {
        private int draws;
        public string ModuleName => "Test";
        public int PixelByteCount => 3;
        public event IntermediateFrameHandler? IntermediateFrameReady { add { } remove { } }
        public bool RestartRequested => draws == restartAt;
        public void Initialize() => events.Add($"init {number}");
        public void Blank() => events.Add($"blank {number}");
        public void DrawFrame()
        {
            draws++;
            if (number == 2) stop.Cancel();
        }
        public void CopyPixelsTo(Span<byte> destination)
        {
            Assert.IsFalse(RestartRequested, "A torn-down board must never be published.");
            destination.Fill(draws == 0 ? (byte)0 : (byte)number);
        }
        public void Shutdown()
        {
            events.Add($"close {number}");
            if (cancelOnClose) stop.Cancel();
        }
        public PlaybackResult GetPlaybackResult() => new(ModuleName, [], 0, 0, 0, 0, 0, new Dictionary<string, long>());
        public void Dispose() => events.Add($"dispose {number}");
    }
}
