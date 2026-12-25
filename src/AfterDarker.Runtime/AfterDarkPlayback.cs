namespace AfterDarker.Runtime;

/// <summary>One serialized worker task owns the guest. It never touches UI objects.</summary>
public static class AfterDarkPlayback
{
    /// <summary>Run original module code and publish completed frames plus explicitly configured intermediate images.</summary>
    /// <param name="file">Original bytes of a supported AD module.</param>
    /// <param name="options">Host settings interpreted by the selected module profile.</param>
    /// <param name="frames">Latest-frame mailbox; the worker never accesses WPF objects.</param>
    /// <param name="stop">Cancellation observed between bounded guest calls, allowing orderly cleanup.</param>
    /// <remarks>See docs/wpf-player.md for ownership and docs/mondrian-session.md for cleanup rules.</remarks>
    public static Task<PlaybackResult> RunAsync(byte[] file, PlaybackOptions options,
        LatestFrameMailbox frames, CancellationToken stop) => RunAsync(file, options, frames, stop, DiagnosticOptions.Recent);

    /// <summary>Run verified original bytes, guest libraries and any external map on one worker.</summary>
    public static Task<PlaybackResult> RunAsync(AfterDarkFiles files, PlaybackOptions options,
        LatestFrameMailbox frames, CancellationToken stop) =>
        RunAsync(files.Module, options, frames, stop, DiagnosticOptions.Recent, libraries: files.Libraries, bitmap: files.Bitmap);

    internal static Task<PlaybackResult> RunAsync(byte[] file, PlaybackOptions options,
        LatestFrameMailbox frames, CancellationToken stop, DiagnosticOptions diagnostics,
        SessionTiming? timing = null, IReadOnlyList<GuestLibrary>? libraries = null, byte[]? bitmap = null) =>
        Task.Run(() => PlaySessionsAsync(() => SupportedModules.Open(file, options,
            timing: timing ?? SessionTiming.Live(), diagnostics: diagnostics, libraries: libraries, bitmap: bitmap),
            frames, stop));

    /// <summary>RESTART_ME replaces the guest on this worker while keeping the mailbox and frame sequence.</summary>
    internal static async Task<PlaybackResult> PlaySessionsAsync(Func<IAnimationSession> open,
        LatestFrameMailbox frames, CancellationToken stop)
    {
        stop.ThrowIfCancellationRequested();
        long drawCalls = 0, changedFrames = 0, restarts = 0;
        while (true)
        {
            using var session = open();
            long startDraw = drawCalls;
            bool restart = await PlayBoardAsync(session).ConfigureAwait(false);
            // A stop never interrupts the guest stack. A fault bypasses guest cleanup
            // and the using scope still releases Unicorn. Never retry a failed shutdown.
            session.Shutdown();
            if (!restart || stop.IsCancellationRequested)
                return session.GetPlaybackResult() with { CompletedRestarts = restarts };
            if (drawCalls - startDraw <= 1)
                throw new InvalidOperationException($"{session.ModuleName} requested a restart without completing a frame.");
            if (restarts < long.MaxValue) restarts++;
        }

        async Task<bool> PlayBoardAsync(IAnimationSession session)
        {
            // The first board may display a loading image while initialization continues.
            void ShowLoadingImage(ReadOnlySpan<byte> pixels, TimeSpan hold)
            {
                if (!stop.IsCancellationRequested)
                    frames.Publish(pixels, new(drawCalls, changedFrames) { IsIntermediate = true });
            }
            session.IntermediateFrameReady += ShowLoadingImage;
            try { session.Initialize(); }
            finally { session.IntermediateFrameReady -= ShowLoadingImage; }
            session.Blank();
            byte[] previousFrame = new byte[session.PixelByteCount];
            byte[] currentFrame = new byte[session.PixelByteCount];
            session.CopyPixelsTo(previousFrame);
            frames.Publish(previousFrame, new(drawCalls, changedFrames));
            var pacer = new FramePacer(TimeSpan.FromSeconds(1.0 / 60));
            session.IntermediateFrameReady += (pixels, minimumDisplayTime) =>
            {
                long currentDraw = drawCalls == long.MaxValue ? long.MaxValue : drawCalls + 1;
                if (stop.IsCancellationRequested || !PublishChanged(pixels, currentDraw, isIntermediate: true)) return;
                stop.WaitHandle.WaitOne(minimumDisplayTime);
            };
            try
            {
                while (true)
                {
                    stop.ThrowIfCancellationRequested();
                    session.DrawFrame();
                    if (drawCalls < long.MaxValue) drawCalls++;
                    // The guest may already have torn down its artwork. Leave the
                    // last complete frame visible until its successor finishes BLANK.
                    if (session.RestartRequested) return true;
                    session.CopyPixelsTo(currentFrame);
                    PublishChanged(currentFrame, drawCalls);
                    await pacer.WaitForNextFrameAsync(stop).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException) when (stop.IsCancellationRequested)
            {
                return false;
            }

            bool PublishChanged(ReadOnlySpan<byte> pixels, long currentDraw, bool isIntermediate = false)
            {
                if (pixels.SequenceEqual(previousFrame)) return false;
                if (changedFrames < long.MaxValue) changedFrames++;
                frames.Publish(pixels, new(currentDraw, changedFrames) { IsIntermediate = isIntermediate });
                pixels.CopyTo(previousFrame);
                return true;
            }
        }
    }
}
