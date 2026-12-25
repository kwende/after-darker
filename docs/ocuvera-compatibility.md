# Hosting original AD modules in Ocuvera Toasters

**December 24 Marbles support.** [Marbles](ocuvera-integration.md#marbles)
shares AD_RSRC and WIN87EM with Aquatic Realm. The shared playback worker
handles the guest's request to restart on a full board and retains the
same mailbox. Direct `IAnimationSession` clients should check
`RestartRequested` after a draw and close that guest before opening a new
one. The property defaults to false. No Ocuvera adapter changes are required.

**December 24 Vertigo support.** [Vertigo](ocuvera-integration.md#vertigo)
needs only its exact .AD file. Palette ownership stays inside the guest
renderer. The worker publishes the usual RGB frames when palette changes
affect visible pixels, even on draws without geometry. The optional
`LocalHeapSnapshot.ReleasedAtUnload` distinguishes the final fixed buffer
from guest frees. No Ocuvera adapter or settings changes were required.

**December 24 Globe support.** [Globe](ocuvera-integration.md#globe)
adds a verified external bitmap to `AfterDarkFiles`. `AfterDarkPlayer` and
the standalone player pass that input through the shared runtime. Direct
`SupportedModules.Open` callers must also provide the bitmap for this revision.
The Ocuvera adapter and saved settings stay unchanged.

**December 24 shared libraries.** [Aquatic Realm](ocuvera-integration.md#aquatic-realm)
is the first original with dependencies. Discovery pairs the selected module
with both verified DLLs before admitting it to rotation. `AfterDarkPlayer`
rechecks all three files and passes them to the [session linker](architecture.md#361-keep-original-win16-libraries-available-as-a-design-option)
on one worker. Ocuvera's adapter and delivery format are unchanged. [LoadLibrary](research/ad-rsrc-investigation.md#original-win87em)
can return started guest dependencies or [resident GDI and USER instances](research/marbles.md#compatibility-model). It cannot fetch absent
DLLs. `HasShutdownEvidence` checks the additional WEP calls when present.

The [segment locks](win16-implementations.md#automatic-data-segment-locks)
belong to Win16ApiState and may span calls. The playback result's
OutstandingLocks and Ocuvera's cleanup checks retain their existing
meaning. GlobalHeap.Frees includes module unloads. ModuleReleases and
ModuleBytesReleased expose that subset of successful frees.

[GetDeviceCaps](win16-implementations.md#display-capabilities) uses the
session's guest resolution. Ocuvera's AfterDarkScene continues to present
one RGB24 bitmap on all monitors. No adapter or installation change is needed.

[GetDC(0)](win16-implementations.md#common-screen-dcs) borrows a context
over that same guest display. It creates no native DC or extra worker.
PlaybackResult adds LiveScreenDcs and PeakScreenDcs. The runtime checks
for leaks after library shutdown, so AfterDarkScene needs no new cleanup.

[C argument order and cleanup](runtime-code-map.md#far-c-calls) are
internal to the guest import gateway. Ocuvera uses the player API and
does not interpret import stack frames. The higher Aquatic Realm
instruction budget is confined to its own profile.

[Palette selection](win16-implementations.md#palette-selection) stays
within each guest DC. The stock handle consumes no owned palette slot.
[Bitmap stretch mode](win16-implementations.md#bitmap-stretch-mode) is
another per-DC setting, independent of WPF scaling and mirroring.
[StretchDIBits](win16-implementations.md#stretchdibits) writes to the
selected guest surface. Diagnostic copies from a failed initialization
remain separate from playback frames. The RGB24 presentation format and
the Ocuvera adapter remain unchanged. [Text layout](win16-implementations.md#text-layout)
also runs entirely in guest coordinates. Ocuvera receives the rendered
pixels and needs no font or measurement service.
[Monochrome masks](win16-implementations.md#compatible-bitmaps) also stay
inside Core, including [explicit mask allocations](win16-implementations.md#createbitmap).
Device [bitmap transfers](win16-implementations.md#bitmap-bits) also stay
in Core. AQUA raises its budgets specifically for INITIALIZE. The existing intermediate
frame mechanism sends its loading image to the same mailbox before BLANK.
[Module ownership](research/ad-rsrc-investigation.md#the-184-bytes) balances
the global heap at shutdown.

[Private profile reads](win16-implementations.md#private-profile-strings)
use guest defaults except for Globe's fixed map selection. Ocuvera supplies
no INI files. Its settings remain separate from the modules' preferences.

The [multi-segment allocator](win16-implementations.md#one-handle-across-multiple-segments)
retains the existing page budget and one global heap record per allocation.
The Ocuvera scene uses AfterDarkPlayer and supplies no segment pool. Its
adapter and deployment are unchanged. Other IGuestSegmentPool providers
default to the existing single-segment limit unless they implement larger
blocks and the corresponding first-selector lookup.

**Logical palettes.** PlaybackResult adds LivePalettes and PeakPalettes.
The runtime fails shutdown if a logical palette remains live. The current
Ocuvera adapter requires no change to consume frames. Its independent
AfterDarkPlaybackCheck cleanup list does not yet include LivePalettes.
Include that counter when adding a palette-using profile to the suite.

**October 4 implementation:** Both [publishing](localappdata-publishing.md) and
[the original-module adapter](ocuvera-integration.md) are implemented. The installed
Ocuvera `.scr` passed playback, native-scene rotation, restart and cleanup for all
18 supported artifacts. Treat the assessment below as historical design context;
the integration guide records current contracts and remaining proof gaps.

**Current direction, updated October 4:** see the refreshed
[single-entry integration plan](ocuvera-integration-plan.md), based on After
Darker `a5683f2` and a fresh inspection of Ocuvera `db2e78e`. Use one **After Dark**
catalog entry with internal selection of a supported original. Small Ocuvera
interface changes are explicitly welcome. The owner prefers Visual Studio folder publishing to
`%LOCALAPPDATA%\OcuveraToasters` on two owned machines with Visual Studio;
complete Release output is also acceptable initially. Installers, NuGet delivery,
public feeds and single-file `.scr` bundling are optional, not prerequisites.
The implementation/deployment suggestions below are the earlier assessment;
the new plan supersedes individual-entry and mandatory packaging recommendations.
The lifecycle, resource-ownership and proof boundaries remain applicable.
The December 24 display request supersedes September's primary-only policy.
All displays present the primary scene's shared WPF bitmap.

Assessment date: 2026-09-20. Source snapshots: After Darker `ddd273c` (Shapes
merged) and Ocuvera Toasters `db2e78e` (`stained glass`). Both working trees were
clean on `main` when inspected. Ocuvera was inspected locally without changes.

Scope update, 2026-09-27: the owner selected [26 Milestone 1 screensavers](milestones/milestone-1.md)
to finish before this integration. Delivering those originals in the Ocuvera
collection is part of the v1 goal. This changes prioritization, not the verified
consumer API snapshot below; re-inspect Ocuvera before implementing its adapter.

**Conclusion:** the architecture already fits. The substantial remaining work
is packaging native execution and integrating lifecycle management, rather
than rewriting emulation or drawing. The owner controls both projects and
explicitly allows changes to Ocuvera's scene interfaces; existing native scenes
can implement new runtime hooks as no-ops where appropriate.

This document is a source-based assessment and implementation proposal. No
NuGet package, Ocuvera integration, multi-monitor run or published `.scr` runtime
test was performed for this assessment. Existing After Darker execution evidence
is recorded in [current status](current-status.md); it does not establish those
new delivery scenarios.

## Responsibility boundary

```mermaid
flowchart TD
    Collection[Ocuvera selection, duration, settings and windows] --> Adapter[Original AD module and scene adapter]
    Files[User-supplied supported AD files] --> Adapter
    Adapter --> Runtime[AfterDarker.Runtime: loader, guest, Win16 APIs and lifecycle]
    Runtime --> Frames[Copied RGB frames and typed metadata]
    Frames --> Presenter[Ocuvera UI thread: WriteableBitmap and Image]
```

Ocuvera owns which screensaver runs, for how long, where its windows appear and
when user input ends the application. After Darker owns the guest machine,
module lifecycle, Win16 behavior, drawing surface and guest pacing. A generic
adapter connects those responsibilities. The September 29 design groups originals
under one After Dark catalog entry, retaining each original's internal identity.

The existing tutorial and standalone WPF player remain valuable consumers of
the library. Neither should become an obligatory dependency of Ocuvera.

## What already matches

| Concern | Current source evidence | Consequence |
| --- | --- | --- |
| Managed platform | Ocuvera targets `net10.0-windows`; Core and Runtime target `net10.0` | No framework migration is needed for this consumer. Native execution currently targets Windows x64. |
| Module selection | Ocuvera's `IScreensaverModule` supplies identity, duration, monitor mode and `CreateScene` | Register originals as ordinary catalog entries so the existing random selector and enable/disable settings can include them. |
| Scene presentation | `IScreensaverScene` exposes attach, detach, resize and update; Whitney places an `Image`/`WriteableBitmap` on the scene canvas | The adapter can use the same pattern. The scene interface does not impose a pixel format. |
| Reusable execution | `IAnimationSession` and `SupportedModules` are already in a separate Runtime class library | No loader or Win16 implementation needs copying into Ocuvera. |
| Background playback | `AfterDarkPlayback.RunAsync` owns sequential execution, pacing, cancellation and cleanup | Ocuvera's UI rendering callback should copy available images, not execute guest drawing calls. |
| Pixel transfer | `LatestFrameMailbox` copies packed RGB24 bytes and `FrameInfo`; our WPF player uses `PixelFormats.Rgb24` | Ocuvera can also own an RGB24 bitmap. Whitney's BGRA32 choice does not require conversion across the suite. |

Important source entry points in this repository:

- [Runtime project](../src/AfterDarker.Runtime/AfterDarker.Runtime.csproj),
  [session contract](../src/AfterDarker.Runtime/IAnimationSession.cs),
  [supported modules](../src/AfterDarker.Runtime/SupportedModules.cs).
- [Background playback](../src/AfterDarker.Runtime/AfterDarkPlayback.cs),
  [mailbox](../src/AfterDarker.Runtime/LatestFrameMailbox.cs),
  [WPF presenter/lifecycle example](../src/AfterDarker.Wpf/MainWindow.xaml.cs).
- [Session timing](../src/AfterDarker.Runtime/SessionTiming.cs),
  [playback options](../src/AfterDarker.Runtime/PlaybackOptions.cs),
  [WPF ownership guide](wpf-player.md).

In the Ocuvera checkout, inspect `screensaver/Modules/IScreensaverModule.cs`,
`IScreensaverScene.cs`, `ScreensaverSceneContext.cs`,
`ScreensaverModuleCatalog.cs`, and `Whitney/WhitneyScene.cs`; then
`screensaver/Scene/ScreensaverSceneHost.cs`, `ScreensaverManager.cs`,
`ScreensaverWindowManager.cs`, `ScreensaverInputCloser.cs`,
`screensaver/MainWindow.xaml.cs` and `screensaver/App.xaml.cs`.

## Work needed

### 1. Make the existing libraries portable packages

Start with an `AfterDarker.Runtime` NuGet package depending on an
`AfterDarker.Core` package. Keep WPF presentation in Ocuvera's adapter initially;
a shared WPF presenter library can follow if actual duplication warrants it.
Do not package the current WPF executable as the integration API.

The current Runtime project restores a pinned native Unicorn DLL into the
repository's ignored `artifacts/` directory through a PowerShell build target.
That works in this checkout, but is not a consumer deployment contract. Put the
verified Windows DLL in `runtimes/win-x64/native/unicorn.dll` in the package,
with reproducible producer-side restoration, dependency notices, XML docs and
version metadata. A consuming build should not need our repository layout or
restore script. This is the [NuGet native-asset layout](https://learn.microsoft.com/en-us/nuget/create-packages/native-files-in-net-packages).

Keep the managed binding and native DLL pinned together. Test a local-feed
package from a consumer outside this solution so project references and files
already beside the tutorial executable cannot mask missing assets.

### 2. Establish an explicit executable requirement for Unicorn

Our pinned engine has an observed CFG incompatibility in the .NET 10 host:
native `longjmp` validation failed until the generated executable was built with
CFG disabled. See [the recorded experiment](tutorials.md#dependencies-and-windows-setup)
and [upstream issue 2281](https://github.com/unicorn-engine/unicorn/issues/2281).
This affects the process hosting Unicorn, not just the After Darker assembly.

The current `configure-tutorial-apphost.ps1` intentionally accepts only named
After Darker outputs in this checkout. A package cannot reuse that restriction
unchanged, or silently broaden it to arbitrary consumers. Define and test an
explicit consumer build opt-in, scoped to generated application outputs, if we
retain this engine/workaround. Account for the current `editbin` build-tool
requirement. Never modify the shared .NET host or global Windows settings.

Ocuvera's `SingleFileScr.pubxml` already requests Windows x64, self-contained
single-file output and `IncludeNativeLibrariesForSelfExtract=true`. .NET can
bundle native libraries with that setting and extract them before loading;
the deployed runtime can remain one `.scr` while original AD files remain
external. See [.NET single-file deployment](https://learn.microsoft.com/en-us/dotnet/core/deploying/single-file/overview#native-libraries).

Prove native resolution and CFG configuration in both development output and
the actual published `.scr`. Ocuvera copies the generated `.exe` to `.scr` in
build/publish targets, so target ordering must preserve the intended settings
in the final file, before any signing. A working project reference alone does
not prove this. If changing the full host's CFG setting is unsuitable, an
isolated worker executable is an alternative with additional IPC/deployment
work; it is not necessary to design that larger solution before this test.

### 3. Let Ocuvera await runtime shutdown

Today Ocuvera's rotation disposes windows synchronously. `MainWindow.Closed`
disposes its scene, and input handlers call `Application.Shutdown()` directly.
After Darker requests cancellation, lets a bounded active guest call finish,
then executes CLOSE/WEP at a healthy stack boundary and disposes Unicorn. A
guest fault skips guest cleanup but still releases native resources.

Add an awaitable stop/lifetime contract through Ocuvera's scene, host and
rotation/exit coordination. Existing native scenes can return a completed
`ValueTask` when no asynchronous work is necessary. Shutdown should be
idempotent and safe during startup, playing, stopping and failure. Stop
presentation and account for the old worker before starting its replacement;
input-driven application shutdown must also await worker completion. Avoid
blocking the dispatcher with synchronous waits or leaving unobserved tasks.

The adapter should expose/observe worker completion and report module faults to
the manager. The manager can exclude a failed module for that run and continue
the collection. This recovers managed playback failures; an in-process native
crash is not isolated merely because execution uses a background task.

A small public player object wrapping start, frame access, completion and
`StopAsync` would make this easier for both hosts. Its exact API is still a
design choice; preserve the simpler `IAnimationSession` for tutorials/tests.

### 4. Describe and discover supported originals

Expose typed catalog descriptors: stable ID, display name, supported artifact
identity, dimension constraints and supported/default options. Today
`SupportedModules.Identify` returns a name from a hash switch, while some
constraints live in profiles. Consumers should not replicate those switches.

Ocuvera should discover a configured external module directory, validate files,
and register available recognized modules. Missing files/unknown revisions need
diagnostics without preventing its native collection from running. Use distinct
identities such as `afterdark-shapes` / `Shapes (Original Win16)` alongside the
existing native `shapes` entry. These are internal original identities; the newer
plan deliberately exposes one grouped After Dark entry with its own selection.

At the initial assessment, recognized artifacts covered Mondrian, Spiral Gyra, Rainstorm,
Fade Away, Lasers, Magic, String Theory, Zot!, Hard Rain and Shapes. Packaging
does not add support for other modules or other revisions. Their current
profile choices and limitations remain: for example, Fade Away runs Radar on
white initial pixels and eventually stays black. Desktop capture and other
styles are separate work; expose capability-specific controls only when proven.

### 5. Share the primary scene's bitmap across monitors

Keep guest resolution separate from WPF viewport size. A fixed 640x480 guest
is a useful first integration setting, scaled by the presenter with an explicit
aspect-ratio policy. The current general limit is 2048 pixels per dimension,
and profiles can add minimum sizes. A 4K monitor or wide virtual desktop cannot
simply be passed through as the guest dimensions. Resizing the display need not
restart or resize the guest.

Retain the current intermediate-image mechanism: Rainstorm and Zot! draw and
erase flashes inside one guest DRAWFRAME. Copying only when DRAWFRAME returns
loses those images. The existing worker publishes checkpoints and applies the
documented short holds; the adapter should consume that stream. A latest-frame
mailbox still cannot guarantee a stalled UI sees every transient image.

The owner requested exact mirroring on December 24. Ocuvera's **MirroredBitmap**
mode keeps one guest, one sequential worker and one mailbox consumer. Each WPF
window holds its own image element on the same UI dispatcher. They all use the
same mutable bitmap as their source. Resizing or changing DPI only affects
presentation. Displays can have different margins and refresh timing.
Ocuvera's existing **PerMonitorDuplicate** mode creates independent scenes
with matching seeds and would violate the one-worker guarantee here.

## Delivery milestones and proof

Gravity's compatibility increment leaves `IAnimationSession` and frame delivery
unchanged. `PlaybackResult` gains additive live/peak bitmap and memory-DC counts
plus current bitmap bytes, and session shutdown verifies that owned GDI storage
is released. These are host-independent diagnostics useful to the eventual
adapter; existing scenes need no new hooks. Ocuvera's current synchronous scene
interface and WriteableBitmap presentation were rechecked during this change.
No Ocuvera source was changed. Packaging/integration remains parked while the
module collection is completed.

1. **Independent package/deployment proof:** pack Core/Runtime to a local feed;
   restore a small Windows x64 host outside this repository; execute a
   source-owned guest fixture through the packaged native engine. Verify both
   ordinary apphost and Ocuvera-style single-file `.scr` output. Resolve the
   executable/CFG requirement here before building a larger host API.
2. **One original in the real collection:** add a generic adapter and awaitable
   scene shutdown; show original Shapes at 640x480 on one display, rotate to
   Whitney and back, then stop through the normal input path. Verify worker and
   guest resource cleanup. Keep originals distinct from native recreations.
3. **Collection readiness:** discover all available supported originals; verify
   selection/settings, repeated rotation, missing/invalid files, initialization
   and playback failures, cancellation during startup/drawing, lightning
   presentation, primary placement and mirrored secondary images. Soak-test CPU, memory and
   handles over many rotations, then repeat in the final published artifact.

Public tests should use generated/source-owned fixtures and fake playback
workers for lifecycle tests. Real AD acceptance remains opt-in and local. Do
not include modules, private captures or developer-local paths in package
contents. Preserve the educational console and standalone WPF regression checks.

Before distributing packages, choose After Darker's currently undecided project
license and record dependency redistribution terms/notices. The pinned Unicorn
release declares [GPLv2](https://github.com/unicorn-engine/unicorn/blob/2.1.3/COPYING);
ownership of both application repositories does not remove third-party terms.
This is a distribution task distinct from proving the local integration.

The durable model is: **Ocuvera chooses and presents; After Darker executes;
the adapter manages their shared lifetime and transfers images.** Future module
support should usually arrive through an updated runtime package and catalog,
without a new Ocuvera drawing implementation.

## Bitmap-family compatibility check (2026-09-20)

Rechecked the current `screensaver/Modules/IScreensaverScene.cs`: its synchronous
Attach/Detach/Resize/Update contract remains the future adapter boundary.
This work adds four profiles and UI-independent Core resource/raster services;
`IAnimationSession`, frame transport and timing contracts are unchanged.
`PlaybackResult.LiveRegions` / `PeakRegions` are additive diagnostics for future
shutdown assertions. Resource bytes come from the supplied module, without
developer paths or WPF dependencies. No changes were made to Ocuvera, and package
publication / single-file .scr behavior remain unproven and deliberately parked.

## Rendering follow-up — 2026-09-21

The native GDI playback spike was removed after it failed to establish a clear
quicker/easier delivery path. There is no renderer selection or native DC thread
ownership requirement for an Ocuvera adapter. Existing copied RGB frames,
sequential guest ownership and awaitable shutdown remain the contract. Puzzle
is another supported profile, with no adapter-specific rendering code needed.
This does not prove package or single-file integration. See
[the decision](research/native-gdi-spike-decision.md).

## Fixed global heap (2026-12-23)

The session owns its segment pool and rejects successful shutdown with live
guest global allocations. `PlaybackResult.GlobalHeap` adds detached counters.
Existing consumers can continue checking shutdown and lock state unchanged.
No change to scene scheduling, frame delivery, discovery or deployment.
At this step Penrose still used a private test profile.

## Polygon drawing (2026-12-23)

The [Penrose profile](research/penrose-regions.md) produces color
tiles using the same copied RGB surface. Region geometry, object ownership
and the optional host drawing area are internal to the guest session.
Ocuvera's existing adapter and catalog pick up the supported identity on
discovery. The production profile caps guest dimensions at 800×600 and sets
eight million instructions per invocation. Both WPF hosts use 640×480.
Existing limits on other profiles remain unchanged. Source callers can
still specify an explicit instruction limit. The optional constructor
argument on AfterDarkSession and MondrianSession now uses nullable int,
so precompiled consumers calling these constructors should rebuild.
AfterDarkPlayer and its mailbox and stop contract are unchanged.

Stop during draw 125 completed after the guest returned, taking about
1.2 seconds in the controlled check. The [packaged host test](ocuvera-integration.md)
checks resource release, rotation, restart and overnight selection. Its
offscreen mode omits physical monitor placement.

## December 23 update for Mountains

[Mountains](research/mountains.md) joins the same 640×480 RGB player through
hash discovery. Input stays with Ocuvera. The guest sees no pressed buttons.
Text and polygon rendering stay in Core. A completed landscape can persist
with no new mailbox image while the guest continues accepting DRAWFRAME.
The adapter already retains the last bitmap until the next change. The
[published check](ocuvera-integration.md) covers rotation and shutdown using
the existing scene and player contract.
