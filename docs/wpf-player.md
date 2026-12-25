# Live After Dark player

Open `AfterDarker.sln`, set **AfterDarker.Wpf** as the startup project, and press
F5. With the analyzed `ad/Mondrian.ad` present, the window starts automatically.
Choose **File > Load AD file…** to select an original from the
[supported registry](../src/AfterDarker.Runtime/SupportedModules.cs).
For Mountains, open either `AD20/MOUNTAIN.AD` or the matching `Mountains.ad`. Loading
starts playback automatically; the menu can also switch modules while playing.
The previous guest shuts down before the new one starts. Unsupported files or
versions are rejected by their content hash before stopping an active guest.
Stop lets you change speed and Run a fresh guest. No original modules are distributed.

For [Aquatic Realm](research/ad-rsrc-investigation.md#the-184-bytes),
select `AFTERDRK/AD20/AQUA.AD` in a collection containing `WINDOWS/AD_RSRC.DLL`
and `WINDOWS/SYSTEM/WIN87EM.DLL`. You can also place all three verified files
in one directory. The player checks the helpers before replacing a running
guest. Fixed controls and silent playback apply. The original spawning message
is visible during sprite preparation. The first completed BLANK replaces it.

[Mountains](research/mountains.md) runs the original Earth view with complexity 3
and zoom 50. Its generic speed control is disabled. The module displays a
status line, builds the terrain, then holds the finished landscape between
redraws. The first two live checks saw new landscapes about 14 seconds apart.

Can of Worms uses ten eleven-segment worms on a white image. GeoBounce uses a
colored/shaded tetrahedron. Nocturnes uses colored eyes decoded from its own
bitmap resource. Punch Out cuts circular holes in a white image. These four
profiles have fixed controls and run silently; their generic speed selector is
disabled. Minimum size is 128×128, and Punch Out reserves room for its bitmap
border by limiting each dimension to 2028. See the
[four-module evidence and visual limits](research/bitmap-module-family.md).

Gravity uses four balls, size 20, Clear Screen and Sound off; the generic speed
selector is disabled. Its original code constructs a bitmap mask strip and draws
colored ball trails through it. Sound calls receive explicit unavailable-device
responses even when the module calls them with Sound off. Supported guest sizes
start at 64x64. See [the bitmap/sound behavior and verification](research/gravity-execution.md).

Stained Glass uses Complexity 10, Duplication 100 and Color 100; its generic speed
selector is disabled. The original code draws and copies repeated patterns using
window origins and XOR raster mixing. Host presentation remains at the shared
60-Hz cadence. Three-pixel strokes approximate native GDI; see
[the tested configuration and raster boundary](research/stained-glass-execution.md).

Spheres uses Max Size 55, Offset 5, Clear Every 100 and Clear Screen First. Each
DRAWFRAME draws one shading band; 34 calls finish a sphere. The speed selector
is disabled. Choose the **Spheres** F5 launch profile or load the original AD30
`SPHERES.AD`. See [the palette adaptation and verification](research/spheres-execution.md).

Shapes uses Color and Clear Screen First. Each original DRAWFRAME paints one
random rectangle or ellipse. The speed selector is disabled; the host uses its
existing 60-Hz pacing. PALETTERGB's components are rendered directly as RGB,
without historical palette matching. See [the execution and preview notes](research/shapes-execution.md).

Hard Rain uses five drops, size 20 and Clear Screen First. Its speed selector is
disabled. Original code grows colored rings with two-pixel then one-pixel pens,
erases them and creates replacements. The host supplies square-pixel aspect
values and a deterministic software ellipse; its edges are close to, but not
pixel-exact with, modern GDI. See [the measured boundary](research/hard-rain-execution.md).

Rainstorm uses fixed strength/lightning/drops/wind controls (`60/50/52/40`);
its speed selector is disabled because that module has no speed control.
Lightning is now visible: the worker presents the first inverted image for
80 ms, then the original code restores it and continues drawing rain. The
countdown remains controlled by the guest; the hold is a modern presentation
choice. See [Rainstorm's evidence and timing boundary](research/rainstorm-execution.md).

Fade Away uses its **Radar** effect on an all-white starting image. The original
code erases it in two sweeps, finishes with black, and then leaves the screen
black. Stop/Run creates a fresh white image. Its speed selector is disabled;
other Fade Away effects and desktop capture are not offered yet. See the
[initial-image and completion notes](research/fade-away-execution.md).

Lasers runs three rays with a fixed 30-position trail, color-speed control 50,
and Clear Screen First enabled. Its speed selector is disabled in this version.
The original code allocates and writes its ray history through the shared
[Win16 local heap](win16-local-heap.md); see [execution evidence](research/lasers-execution.md).

Magic uses a 100-line history, horizontal mirroring, line-speed control 100 and
color-speed control 85. Its generic speed selector is disabled. The original
code manages a circular line history through the same heap and draws/erases
the mirrored lines through the existing pen services. See
[Magic's execution evidence](research/magic-execution.md).

String Theory uses three groups of 100 strings, color-speed control 96 and
Clear Screen First. Zot! uses Few Forks (33) and Stormy frequency (100).
Both disable the generic speed selector. String Theory reuses the existing
movable heap/line-history mechanism; Zot! uses fixed blocks for each bolt.
See [String Theory](research/string-theory-execution.md) and
[Zot!](research/zot-execution.md) for the tested settings and proof boundaries.

From the repository root:

```powershell
dotnet run --project src/AfterDarker.Wpf --no-launch-profile
# Or supply a path:
dotnet run --project src/AfterDarker.Wpf --no-launch-profile -- C:\path\Mondrian.ad
```

Supported modules execute their original, hash-checked Win16 code through
`AfterDarkSession<TState>`. Mondrian's tutorial facade uses that same runtime.
Spiral adds five pen/line imports; see the [execution notes](research/spiral-gyra-execution.md).
The file picker accepts AD files generally. The registry verifies the bytes
and the library checks required companions. Renaming an unknown image to
Mondrian.ad cannot bypass validation.

## Ownership and presentation

```text
serialized background task                 WPF dispatcher
  IAnimationSession                             WriteableBitmap
  original DRAWFRAME                          640 x 480 RGB24
  reusable RGB buffers                       reusable RGB buffer
        -> one pending frame (locked copy) -> WritePixels -> Image
```

`AfterDarkPlayback` is the worker; it never accesses WPF objects. Awaiting its
pacer may move it between pool threads, but no two guest calls overlap. The
mailbox atomically transfers pixels with their counters. A slow presenter
receives the newest pending frame; it cannot accumulate stale queued frames.
An unchanged guest image does not produce another transfer.

Rainstorm and Zot! also publish images **during** DRAWFRAME. Rainstorm inverts
and restores the surface; Zot! draws and erases a bolt before returning. A profile can
name original import-return addresses where an image is ready;
`ImportFrameCapture` matches those addresses and import identities after normal
gateway dispatch, outside the native hook. The worker copies the supplied RGB
image to the same mailbox, marked `FrameInfo.IsIntermediate`. That marker and
the pixels move atomically together. Completed images have the marker cleared.
The callback cannot reenter or dispose the session.

For Zot!, the worker holds a changed image for 80 ms to give the dispatcher time
to present it. This is an explicit modern pacing adaptation. The guest's CPU
delay loops still execute. There are at most 32 checkpoint visits per DRAWFRAME,
each with a configured hold of at most 100 ms; the mailbox still retains just
one image. Rainstorm uses the same 80-ms hold only for its inverted flash;
normal drawing resumes without a second hold. A heavily stalled dispatcher can
miss a transient image. Other profiles retain completed-call presentation.

The UI owns the bitmap and calls
[`WritePixels`](https://learn.microsoft.com/en-us/dotnet/api/system.windows.media.imaging.writeablebitmap.writepixels?view=windowsdesktop-10.0)
on its dispatcher, respecting WPF's
[thread affinity](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/advanced/threading-model).
Window resizing scales the fixed 640x480 guest image with nearest-neighbor
sampling; it does not change the dimensions the module sees.

Live `GetTickCount` and its `GetCurrentTime` alias follow monotonic elapsed milliseconds. DOS date/time and
the initial random seed derive from civil time captured at session creation.
The host requests approximately 60 draws per second, accounting for time
already spent drawing; it never issues a catch-up burst. The original module
still decides whether a call should draw, according to its speed setting.
Timing, initial seed, scaling and presentation cadence are modern host choices,
not proof of original After Dark pacing. Console captures retain fixed time.

Diagnostics retain only the latest 256 records per kind, with lifetime totals.
Native invocation budgets still apply independently to every guest call.
The executable has the same narrowly scoped `/GUARD:NO` apphost adjustment as
the tutorials; see [the engine setup](tutorials.md). No new NuGet dependency is
needed; WPF ships in the .NET Windows desktop framework.

## Local acceptance run

```powershell
dotnet run --project src/AfterDarker.Wpf --no-launch-profile -- --smoke ad/Mondrian.ad artifacts/wpf-smoke/manual
```

This opt-in mode drives the real WPF dispatcher and presenter, waits for at least
30 presentations and a currently visible nonblack image, reads the bitmap back
to check exact published RGB bytes, and
saves `frame.png`, a rendering of the window's own content (`window.png`), and
`report.json`. Outputs stay in ignored local artifacts. A nonzero exit signals
failure. This proves actual WPF presentation of original-code output; it does
not establish Windows 3.1 visual fidelity or indefinite endurance.

To require an actual intermediate image rather than ordinary rain, use:

```powershell
dotnet run --project src/AfterDarker.Wpf --no-launch-profile -- --smoke-intermediate ad/Rainstorm.ad artifacts/wpf-smoke/rainstorm-lightning
```

This variant waits for a nonblack image marked `IsIntermediate`, after at least
30 presentations, before readback and capture. It retains the 30-second deadline,
Stop/restart, optional module switch and close checks. The report records
`RequiredIntermediateImage` and the captured frame's marker. The ordinary
`--smoke` mode still suffices for modules without intermediate checkpoints.

## Stop, close and restart

[Marbles](research/marbles.md#board-lifetime) can ask for a new board
with `RESTART_ME`. The worker leaves the last complete image in place,
runs normal shutdown and disposes the guest before opening the same
verified inputs again. Frame counters continue across boards. The final
`PlaybackResult` reports the last guest's resources and `CompletedRestarts`.
A stop during shutdown ends playback. A restart on the very first draw
is rejected after cleanup to prevent a loop with no animation.

Stop cancels the host loop and pacing wait, and wakes any intermediate-image
hold. It suppresses subsequent intermediate publication while the active call
finishes. An in-flight guest call is allowed
to finish under its existing instruction and time budgets. The worker then
calls original MODULE(CLOSE), followed by WEP(1), verifies their return frames
and balanced locks, and releases Unicorn. Closing the window awaits that same
worker asynchronously; the dispatcher remains free to process events. Run
creates fresh guest memory, timing, handles and pixels each time.

Cancellation is deliberately observed between guest calls. Interrupting a call
halfway through would leave its stack unsuitable for another CALL FAR to CLOSE.
If execution or cleanup fails, no further guest calls are attempted, and the
native engine is still disposed. The UI shows the symbolic failure. Cleanup
ignores the cancelled pacing token but retains bounded native execution: 50,000
instructions per Mondrian/Fade Away/Magic/Hard Rain/Shapes/Spheres invocation, 200,000 for
Spiral Gyra/Rainstorm/Lasers/String Theory/Gravity, or 2,000,000 for Zot!/Stained Glass. Native slices
are one second normally and three seconds for Zot!'s original CPU delay loops;
all retain a five-second cumulative native execution budget. Managed image holds
have the separate bound described above. These are cooperative runtime safeguards,
not an out-of-process watchdog for a defective native library.

CLOSE uses the existing MODULE ABI (three WORD arguments, RETF 6). WEP is a
separate export with one WORD argument and RETF 2; its AX=1 is verified. Mondrian CLOSE
may service 200 saved rectangles plus blanking and locks, so its service budget
is explicitly 208; its other calls retain 128. Spiral uses 768 services because
one invocation can perform 30 drawing iterations. Its CLOSE restores the original
pen and deletes its allocated pens; shutdown checks that none remain.

Rainstorm allows 1,024 service exits per invocation because its 52 drops each
perform point tests and pen/line operations. Its peak owned-pen count was one
in the 300-draw verification; its stock black pen is host-owned.
Lasers also allows 1,024 exits for trail cleanup during periodic regeneration
and CLOSE. Shutdown verifies that its local allocation and locks were released;
native memory is still disposed if the guest faults before it can clean up.
Magic fits the default 128-service budget, releases its line history at CLOSE
and retains no owned pens between drawing calls.
String Theory also uses 128 services and frees its history at CLOSE. Zot! allows
4,096 exits for its bolt/fork work and releases both fixed allocations before
each DRAWFRAME returns. Stained Glass also allows 4,096 service exits for its
pattern construction and duplication. Gravity allows 512 service exits, retains
one bitmap between draws and deletes each temporary memory DC before returning.
All profiles check allocation, lock, pen, brush, bitmap and memory-DC cleanup.
Playback diagnostics and smoke reports expose live/peak bitmap/DC counts and
owned bitmap bytes; clean shutdown must leave all owned storage released.
For Mondrian, with the current system record, CLOSE optionally clears then inverts the saved
rectangles; it does not necessarily leave black pixels. The UI retains the last
presented frame after Stop. Console lessons still end at their original boundary
and dispose without running CLOSE/WEP.

The acceptance run also stops, verifies CLOSE/WEP, starts a fresh session,
presents three more images, and closes the real window while that guest is
active. Both shutdowns must complete, WEP must return one, and no global locks
may remain. A 30-second initial-presentation timeout and bounded restart/close
waits make acceptance failures diagnosable. This is a bounded lifecycle proof,
not a multi-hour endurance test.


To launch Spiral Gyra directly:

```powershell
dotnet run --project src/AfterDarker.Wpf --no-launch-profile -- "ad/Spiral Gyra.ad"
```

To verify switching in the actual WPF application, give smoke mode a final
optional destination module. It validates Stop/restart, then invokes the same
load routine used by the menu while playback is active:

```powershell
dotnet run --project src/AfterDarker.Wpf --no-launch-profile -- --smoke "ad/Spiral Gyra.ad" artifacts/wpf-smoke/spiral-switch ad/Mondrian.ad
```

The acceptance run also checks that unsupported content leaves the active guest
untouched. `report.json` records the module names, completed CLOSE/WEP phases,
remaining/peak pen counts, local-heap capacity/live allocations/locks, and
`IntermediateFrames` (checkpoint visits, not a count of UI presentations).
The native file dialog itself is not automated.

## Puzzle

Use **Puzzle - hand rolled** or load the supported AD30 Puzzle artifact through
**Load AD file**. Its fixed profile selects small tiles, slow motion, no inversion
and unavailable audio. A generated color pattern supplies visible content to
scramble. The normal hand rolled renderer is the only playback path; the native
experiment menu/flag/profiles were removed. See [Puzzle](research/puzzle-execution.md)
and [why the native spike was retired](research/native-gdi-spike-decision.md).

## Publish the standalone player

The **LocalAppData** Visual Studio profile publishes the complete app to
`%LOCALAPPDATA%\AfterDarker`. Its host configuration runs after both Build and
Publish. Use absolute module paths outside the developer checkout; inputs are
not bundled. See [the shared publishing guide](localappdata-publishing.md).
