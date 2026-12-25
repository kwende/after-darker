using System.ComponentModel;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using AfterDarker.Runtime;
using Microsoft.Win32;

namespace AfterDarker.Wpf;

public partial class MainWindow : Window
{
    private const int PixelWidth = 640, PixelHeight = 480, Stride = PixelWidth * 3;
    private readonly WriteableBitmap bitmap = new(PixelWidth, PixelHeight, 96, 96, PixelFormats.Rgb24, null);
    private readonly byte[] display = new byte[Stride * PixelHeight];
    private readonly DispatcherTimer presenter = new() { Interval = TimeSpan.FromSeconds(1.0 / 60) };
    private LatestFrameMailbox? mailbox;
    private CancellationTokenSource? stop;
    private Task<PlaybackResult>? running;
    private PlaybackResult? lastResult;
    private Exception? runError;
    private readonly TaskCompletionSource windowClosed = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private bool closeAllowed, closing, smokeFinishing, loading;
    private readonly string? smokeDirectory;
    private readonly string? smokeSwitchPath;
    private readonly bool smokeRequiresIntermediateImage;
    private int presented;
    private FrameInfo? latest;
    private string? selectedModuleName;

    public MainWindow(string[] args)
    {
        InitializeComponent();
        Screen.Source = bitmap;
        foreach (ushort speed in new ushort[] { 0, 25, 50, 75, 100 })
            Speed.Items.Add(new ComboBoxItem { Content = $"Speed {speed}", Tag = speed });
        Speed.SelectedIndex = 4;
        if (args.Length is 3 or 4 && args[0] is "--smoke" or "--smoke-intermediate")
        {
            ModulePath.Text = args[1];
            smokeDirectory = Path.GetFullPath(args[2]);
            smokeSwitchPath = args.Length == 4 ? args[3] : null;
            smokeRequiresIntermediateImage = args[0] == "--smoke-intermediate";
            Application.Current.ShutdownMode = ShutdownMode.OnExplicitShutdown;
        }
        else ModulePath.Text = args.Length == 1 ? args[0] : FindLocalModule();
        presenter.Tick += Present;
        Closing += OnClosing;
        Closed += (_, _) => { presenter.Stop(); windowClosed.TrySetResult(); };
        Loaded += async (_, _) =>
        {
            if (smokeDirectory is not null) _ = WatchSmokeTimeoutAsync();
            if (File.Exists(ModulePath.Text) || smokeDirectory is not null) await StartAsync();
        };
    }

    private async void Browse_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "After Dark module (*.ad, ADW30.EXE)|*.ad;ADW30.EXE|All files (*.*)|*.*", Title = "Load After Dark module" };
        if (dialog.ShowDialog(this) != true) return;
        try { await LoadModuleAsync(dialog.FileName); }
        catch (Exception error) { MessageBox.Show(this, error.Message, "Unable to load AD file", MessageBoxButton.OK, MessageBoxImage.Information); }
    }
    private void Exit_Click(object sender, RoutedEventArgs e) => Close();
    private async void Run_Click(object sender, RoutedEventArgs e) => await StartAsync();
    private async void Stop_Click(object sender, RoutedEventArgs e) => await StopAsync();

    private async Task StartAsync(AfterDarkFiles? prepared = null)
    {
        if (running is not null) return;
        stop = new CancellationTokenSource();
        mailbox = new(display.Length);
        presented = 0; latest = null; lastResult = null; runError = null;
        Array.Clear(display);
        bitmap.WritePixels(new Int32Rect(0, 0, PixelWidth, PixelHeight), display, Stride, 0, 0);
        SetBusy(true);
        Status.Text = "Loading AD module…";
        string path = ModulePath.Text.Trim().Trim('"');
        ushort speed = (ushort)((ComboBoxItem)Speed.SelectedItem).Tag;
        running = LoadAndRunAsync(path, new(PixelWidth, PixelHeight, speed), mailbox, stop.Token, prepared);
        presenter.Start();
        try
        {
            lastResult = await running;
            Status.Text = $"Stopped. {latest?.ChangedFrames ?? 0:N0} image changes; Guest shutdown completed; native guest released.";
        }
        catch (OperationCanceledException) { Status.Text = "Stopped."; }
        catch (Exception error)
        {
            runError = error;
            Status.Text = $"Unable to run: {error.Message}";
            if (smokeDirectory is not null) await FinishSmokeAsync(error);
        }
        finally
        {
            presenter.Stop();
            running = null;
            stop.Dispose(); stop = null;
            if (!closing) SetBusy(false);
        }
    }

    private async Task<PlaybackResult> LoadAndRunAsync(string path, PlaybackOptions options,
        LatestFrameMailbox frames, CancellationToken cancellationToken, AfterDarkFiles? prepared)
    {
        var file = prepared ?? await AfterDarkLibrary.ReadFileAsync(path, cancellationToken);
        string name = SupportedModules.Identify(file.Module);
        selectedModuleName = name;
        Speed.ToolTip = name switch
        {
            "Rainstorm" => "Rainstorm uses fixed strength, lightning, drop count and wind settings; it has no speed control.",
            "Fade Away" => "Fade Away uses its Radar effect on a white starting image; it has no speed control.",
            "Lasers" => "Lasers uses three rays, a fixed trail width and fixed color-change speed in this version.",
            "Magic" => "Magic uses a 100-line trail, horizontal mirroring, and fixed line/color speeds in this version.",
            "String Theory" => "String Theory uses three groups of 100 strings, color speed 96, and Clear Screen First.",
            "Zot!" => "Zot! uses Few forks and Stormy frequency. Brief lightning images are presented during its drawing calls.",
            "Hard Rain" => "Hard Rain uses five drops, size 20 and Clear Screen First in this version.",
            "Spheres" => "Spheres draws one shading band per update, with fixed size 55, offset 5 and a clear after 100 spheres.",
            "Shapes" => "Shapes uses Color and Clear Screen First; each update draws one original shape.",
            "Stained Glass" => "Stained Glass uses Complexity 10, Duplication 100 and Color 100 in this version.",
            "Puzzle" => "Puzzle uses small tiles, slow motion, no inversion and unavailable audio, on a generated color pattern.",
            "Gravity" => "Gravity uses four colored balls, size 20 and Clear Screen, with audio unavailable.",
            "Marbles" => "Original marbles and bumpers with fixed controls and silent playback.",
            "Globe" => "Original Earth bitmap with fixed rotation and movement.",
            "Clocks" => "Original mantel clock displaying local time. Sound is disabled.",
            "Aquatic Realm" => "Original color aquarium with fixed controls and silent playback.",
            "Mountains" => "Mountains uses Earth, complexity 3 and zoom 50. The module sets the pause between landscapes.",
            "Can of Worms" => "Can of Worms uses ten colored worms with eleven segments on a white starting image.",
            "GeoBounce" => "GeoBounce uses a colored, shaded tetrahedron, size 55 and speed 50.",
            "Nocturnes" => "Nocturnes uses colored eyes and density 50, with audio unavailable.",
            "Punch Out" => "Punch Out uses circular punches, size 40 and speed 5, on a white starting image.",
            _ => "Original module speed; applies on Run"
        };
        Title = $"After Darker — {name}";
        ModuleTitle.Text = name == "Fade Away" ? "FADE AWAY · RADAR" : name.ToUpperInvariant();
        return await AfterDarkPlayback.RunAsync(file, options, frames, cancellationToken);
    }

    private async Task LoadModuleAsync(string path)
    {
        if (loading || closing) return;
        loading = true; LoadMenu.IsEnabled = false;
        SetBusy(running is not null);
        try
        {
            // Validation precedes stopping: a mistaken selection leaves the
            // existing screensaver alive. The new guest is created only after
            // the old worker has run CLOSE/WEP and released its native engine.
            var files = await AfterDarkLibrary.ReadFileAsync(path, CancellationToken.None);
            await StopAsync();
            await Dispatcher.Yield(DispatcherPriority.Background);
            if (closing || windowClosed.Task.IsCompleted) return;
            ModulePath.Text = path;
            _ = StartAsync(files);
        }
        finally
        {
            loading = false; LoadMenu.IsEnabled = !closing;
            if (!closing) SetBusy(running is not null);
        }
    }

    private async Task StopAsync()
    {
        stop?.Cancel();
        var task = running;
        if (task is null) return;
        StopButton.IsEnabled = false;
        Status.Text = "Stopping…";
        try
        {
            lastResult = await task;
            Status.Text = "Stopped. Guest shutdown completed; native guest released.";
        }
        catch { /* StartAsync displays the error. Closing must still release the window. */ }
    }

    private void Present(object? sender, EventArgs e)
    {
        // Only this dispatcher thread touches the WriteableBitmap. The worker
        // copies into a one-frame mailbox; no per-frame dispatcher work is queued.
        if (mailbox is null || !mailbox.TryCopyTo(display, out var frame)) return;
        bitmap.WritePixels(new Int32Rect(0, 0, PixelWidth, PixelHeight), display, Stride, 0, 0);
        latest = frame;
        if (presented < int.MaxValue) presented++;
        Status.Text = $"Running · 640 × 480 · {frame!.ChangedFrames:N0} image changes · {frame.DrawCalls:N0} guest calls";
        // Transient effects legitimately alternate with black. Capture an actual
        // visible effect after the presentation threshold, not its erased image.
        if (smokeDirectory is not null && presented >= 30 && frame.ChangedFrames > 0 &&
            (!smokeRequiresIntermediateImage || frame.IsIntermediate) && display.Any(component => component != 0))
            _ = FinishSmokeAsync(null);
    }

    private void SetBusy(bool busy)
    {
        ModulePath.IsEnabled = BrowseButton.IsEnabled = RunButton.IsEnabled = !busy && !loading && !closing;
        Speed.IsEnabled = !busy && !loading && !closing && selectedModuleName is not ("Rainstorm" or "Fade Away" or "Lasers" or "Magic" or "String Theory" or "Zot!" or "Hard Rain" or "Shapes" or "Spheres" or "Stained Glass" or "Gravity" or "Can of Worms" or "GeoBounce" or "Nocturnes" or "Punch Out" or "Puzzle" or "Mountains" or "Aquatic Realm" or "Clocks" or "Globe" or "Marbles");
        StopButton.IsEnabled = busy;
    }
    private async void OnClosing(object? sender, CancelEventArgs e)
    {
        if (closeAllowed || running is null) return;
        e.Cancel = true;
        if (closing) return;
        closing = true;
        SetBusy(true); StopButton.IsEnabled = false; LoadMenu.IsEnabled = false;
        await StopAsync();
        closeAllowed = true;
        Close();
    }

    private static string FindLocalModule()
    {
        for (DirectoryInfo? dir = new(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "AfterDarker.sln")))
                return Path.Combine(dir.FullName, "ad", "Mondrian.ad");
        return "";
    }

    // Opt-in automated acceptance run uses the actual WPF dispatcher, bitmap,
    // presenter and worker. Outputs are local artifacts, never source assets.
    private async Task WatchSmokeTimeoutAsync()
    {
        await Task.Delay(TimeSpan.FromSeconds(30));
        if (!smokeFinishing) await FinishSmokeAsync(new TimeoutException(
            smokeRequiresIntermediateImage
                ? "WPF did not present a visible intermediate image after at least 30 presentations within 30 seconds."
                : "WPF did not present 30 frames within 30 seconds."));
    }
    private async Task FinishSmokeAsync(Exception? error)
    {
        if (smokeFinishing) return;
        smokeFinishing = true;
        presenter.Stop();
        int firstPresented = presented;
        FrameInfo? firstFrame = latest;
        string firstHash = Convert.ToHexString(SHA256.HashData(display));
        string? switchedFrom = null;
        try
        {
            Directory.CreateDirectory(smokeDirectory!);
            if (error is null)
            {
                // Exercise the same load path as the menu while a guest is
                // active. Unsupported content must leave that worker untouched.
                string unsupported = Path.Combine(smokeDirectory!, "unsupported.ad");
                File.WriteAllBytes(unsupported, []);
                var originalWorker = running;
                bool rejected = false;
                try { await LoadModuleAsync(unsupported); }
                catch (Exception e) when (e is NotSupportedException or InvalidDataException) { rejected = true; }
                if (!rejected || running != originalWorker || running is null || running.IsCompleted)
                    throw new InvalidOperationException("Unsupported selection disturbed the running guest.");
                byte[] readback = new byte[display.Length];
                bitmap.CopyPixels(readback, Stride, 0);
                if (!readback.AsSpan().SequenceEqual(display) || !readback.Any(b => b != 0))
                    throw new InvalidOperationException("WPF readback differs from published pixels or remained blank.");
                SavePng(bitmap, "frame.png");
                UpdateLayout();
                var visual = new RenderTargetBitmap((int)Root.ActualWidth, (int)Root.ActualHeight, 96, 96, PixelFormats.Pbgra32);
                // Render the content at the origin: Root's window-relative
                // margin must not crop the right/bottom edges of this artifact.
                var content = new DrawingVisual();
                using (var context = content.RenderOpen())
                {
                    var bounds = new Rect(0, 0, Root.ActualWidth, Root.ActualHeight);
                    context.DrawRectangle(Background, null, bounds);
                    context.DrawRectangle(new VisualBrush(Root), null, bounds);
                }
                visual.Render(content);
                SavePng(visual, "window.png");
            }
            await StopAsync();
            if (error is null)
            {
                VerifyShutdown();
                // Let the original StartAsync finish its UI cleanup before
                // exercising Run again, just as the enabled Run button does.
                await Dispatcher.Yield(DispatcherPriority.Background);
                if (running is not null || !RunButton.IsEnabled)
                    throw new InvalidOperationException("Stop did not return the window to its runnable state.");
                _ = StartAsync();
                using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                while (presented < 3)
                {
                    if (runError is not null) throw new InvalidOperationException("Restart failed.", runError);
                    await Task.Delay(10, deadline.Token);
                }
                if (running is null) throw new InvalidOperationException("Restart did not retain a running guest.");
                if (smokeSwitchPath is not null)
                {
                    var previousWorker = running;
                    await LoadModuleAsync(smokeSwitchPath);
                    var previousResult = await previousWorker;
                    VerifyShutdown(previousResult);
                    switchedFrom = previousResult.ModuleName;
                    while (presented < 3)
                    {
                        if (runError is not null) throw new InvalidOperationException("Module switch failed.", runError);
                        await Task.Delay(10, deadline.Token);
                    }
                }
                Close(); // exercise the actual Closing handler while playback is active
                await windowClosed.Task.WaitAsync(TimeSpan.FromSeconds(10));
                VerifyShutdown();
            }
            File.WriteAllText(Path.Combine(smokeDirectory!, "report.json"), JsonSerializer.Serialize(new
            {
                Status = error is null ? "passed" : "failed",
                Error = error?.Message,
                RequiredIntermediateImage = smokeRequiresIntermediateImage,
                Presented = firstPresented,
                Frame = firstFrame,
                RgbSha256 = firstHash,
                RestartPresented = presented,
                ClosedWhilePlaying = windowClosed.Task.IsCompletedSuccessfully,
                ShutdownPhases = lastResult?.Phases.Where(p => p.Name == "CLOSE" || p.Name.EndsWith("WEP", StringComparison.Ordinal)).Select(p => new { p.Name, p.StoredAx, p.Registers.Sp, p.Registers.Ds }),
                Module = lastResult?.ModuleName,
                SwitchedFrom = switchedFrom,
                Instructions = lastResult?.Instructions,
                OutstandingLocks = lastResult?.OutstandingLocks,
                LivePens = lastResult?.LivePens,
                PeakPens = lastResult?.PeakPens,
                LiveBrushes = lastResult?.LiveBrushes,
                PeakBrushes = lastResult?.PeakBrushes,
                LiveBitmaps = lastResult?.LiveBitmaps,
                PeakBitmaps = lastResult?.PeakBitmaps,
                LiveRegions = lastResult?.LiveRegions,
                PeakRegions = lastResult?.PeakRegions,
                LiveMemoryDcs = lastResult?.LiveMemoryDcs,
                PeakMemoryDcs = lastResult?.PeakMemoryDcs,
                LiveScreenDcs = lastResult?.LiveScreenDcs,
                PeakScreenDcs = lastResult?.PeakScreenDcs,
                BitmapBytes = lastResult?.BitmapBytes,
                LocalHeap = lastResult?.LocalHeap,
                GlobalHeap = lastResult?.GlobalHeap,
                IntermediateFrames = lastResult?.IntermediateFrames,
                UiThread = Environment.CurrentManagedThreadId
            }, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception failure)
        {
            error = failure;
            try { File.WriteAllText(Path.Combine(smokeDirectory!, "failure.txt"), failure.ToString()); } catch { }
        }
        finally
        {
            await StopAsync();
            closeAllowed = true;
            Application.Current.Shutdown(error is null ? 0 : 1);
        }
        void SavePng(BitmapSource source, string name)
        {
            var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(source));
            using var stream = File.Create(Path.Combine(smokeDirectory!, name)); encoder.Save(stream);
        }
        void VerifyShutdown(PlaybackResult? completed = null)
        {
            if (runError is not null) throw new InvalidOperationException("Playback failed during shutdown.", runError);
            var result = completed ?? lastResult;
            if (result is null || !result.HasShutdownEvidence || result.OutstandingLocks != 0 || result.LivePens != 0 || result.LiveBrushes != 0 ||
                result.LiveBitmaps != 0 || result.LiveMemoryDcs != 0 || result.BitmapBytes != 0 || result.LiveRegions != 0 ||
                result.LiveScreenDcs != 0 || result.LivePalettes != 0 || result.LocalHeap?.Allocations.Count > 0 ||
                result.LocalHeap?.OutstandingLocks > 0)
                throw new InvalidOperationException("Original guest shutdown did not complete with the expected calls and balanced locks.");
        }
    }
}
