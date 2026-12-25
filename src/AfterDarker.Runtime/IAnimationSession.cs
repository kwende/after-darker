namespace AfterDarker.Runtime;

/// <summary>One loaded guest, called sequentially by a single owner.</summary>
/// <remarks>
/// Initialize, Blank, then DrawFrame repeatedly; Shutdown executes guest cleanup, while
/// Dispose releases native resources. See docs/mondrian-session.md for lifecycle rules.
/// No UI types, native pointers, or CPU-engine calls cross this host-facing boundary.
/// </remarks>
public interface IAnimationSession : IDisposable
{
    /// <summary>Verified module identity used for UI labels and diagnostics.</summary>
    string ModuleName { get; }
    /// <summary>Required size of a tightly packed RGB snapshot buffer.</summary>
    int PixelByteCount { get; }
    /// <summary>Optional images during initialization or inside a guest draw call. Consume synchronously; never call back into the session.</summary>
    event IntermediateFrameHandler? IntermediateFrameReady;
    /// <summary>Run the profile startup sequence through INITIALIZE once.</summary>
    void Initialize();
    /// <summary>Execute the original BLANK handler before drawing.</summary>
    void Blank();
    /// <summary>Execute one bounded DRAWFRAME invocation, preserving guest state between calls.</summary>
    void DrawFrame();
    /// <summary>After DRAWFRAME, shut down and dispose this guest before opening its replacement.</summary>
    bool RestartRequested => false;
    /// <summary>Copy completed RGB pixels to caller-owned storage; no guest memory is exposed.</summary>
    void CopyPixelsTo(Span<byte> destination);
    /// <summary>Execute CLOSE and any required WEP from a healthy call boundary; do not call after a guest fault.</summary>
    void Shutdown();
    /// <summary>Return detached, bounded diagnostics before disposing the session.</summary>
    PlaybackResult GetPlaybackResult();
}
