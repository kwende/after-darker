# Original After Dark modules inside Ocuvera

Implemented October 4, 2026. Ocuvera now has one **After Dark (original modules)**
entry alongside its existing native recreations. This is original Win16 execution
inside the x64 `.scr`, through the same runtime used by our tutorials and WPF player.

## Use it

Publish Ocuvera with its **LocalAppData** profile as described in
[the deployment guide](localappdata-publishing.md). Open its settings (launch
`screensaver.exe /c`), select **After Dark (original modules)**, choose the folder
containing your original `.AD` files, and optionally click **Check supported originals**.
Include `ADW30.EXE` in that tree for Starry Night. Discovery checks that filename
and the exact SHA-256. Only the embedded guest dispatcher runs.
Leave the entry enabled and save. The next screensaver startup scans that folder
recursively. Native recreations retain their separate entries and settings.

To try the After Dark entry immediately instead of waiting for the outer random bag:

```powershell
& "$env:LOCALAPPDATA\ADToast\screensaver.exe" /s /debug /module:after-dark
```

Escape exits debug playback; normal playback also exits on mouse/key input.
Use the executable for command-line arguments: shell association launching of a
`.scr` can substitute `/S`. Windows can still use the adjacent `ocuvera.scr` normally.
Windows screensaver registration and timeouts are separate from publishing.

The path is saved as `AfterDarkModuleDirectory` in
`%LOCALAPPDATA%\ocuvera-screensaver\settings.json`, outside the installation folder.
Set this on each machine; no checkout path is compiled into the player. Missing
or unsupported inputs remove After Dark from random eligibility without affecting
native scenes. Forced selection with an empty pool reports a setup error.

## Ownership and selection

```text
Ocuvera's persisted outer random bag
  -> After Dark entry (one slot, 3–7 minute duration)
  -> process-local shuffled bag of distinct supported original hashes
  -> AfterDarkPlayer -> existing AfterDarkPlayback worker -> Win16 guest
  -> copied RGB24 frames -> one mailbox consumer -> WPF WriteableBitmap
     -> one Image per display, each referencing that bitmap
```

The runtime's `SupportedModules.Artifacts` owns stable original IDs, names and
hashes. Ocuvera does not maintain another hash switch. Discovery deduplicates
identical bytes; a second copy does not make that original more likely. Distinct
supported revisions remain distinct inputs. The actual bytes are revalidated at
load to catch a changed file. Scans skip reparse points/unreadable subfolders and
bound file size, depth and visited file count; skipped-input diagnostics are local.

An execution failure excludes that revision for this process and tries the next
available original. Exhausting the pool asks Ocuvera to continue with a native
scene. This is bounded recovery from managed exceptions, not native-crash isolation.
Discovery and playback failures are recorded in
`%LOCALAPPDATA%\ocuvera-screensaver\after-dark.log` (bounded rolling log).

The runtime decodes embedded resources and links the two guest DLLs needed
by Aquatic Realm, Clocks, Globe and Marbles. No proprietary files are copied into
builds or publish output.

## Marbles

Include `AFTERDRK/AD20/MARBLES.AD` or the identical `Marbles.ad` alongside
the two verified guest libraries from the [Globe layout](#globe).
Marbles does not need the Earth map. The shared runtime runs the original
with fixed controls and silent audio. When the module requests
[a fresh board](research/marbles.md#board-lifetime), the worker shuts down
that guest and starts the same original on a new board. Ocuvera continues
the current scene on the same mirrored bitmap and rotation timer.

In a separate seven-minute run, the 640×480 live player received
14,718 changed images from the mailbox across two guest-requested restarts.
The last sample reported 16,803 changed images at draw 16,992. The mailbox
retains only the newest pending image. Stop took 97 ms with zero live
global blocks in the final guest.

The December 24 published SingleFileScr passed native verification and
offscreen playback of **30 originals**. SHA-256
`25D9D9EF7BB8657AE44F7CF315A805F90F670F7C693E4A25C6E7709B48477386`.
Marbles presented eight frames with one mirror, rotated to Whitney, and
presented two more after restart. The first guest released all 250 global
allocations and returned CLOSE=0 and WEP=1. A separate two-original check
observed Whitney, Vertigo, Marbles and Whitney at simulated 11:59 PM,
midnight, 3 AM and 6 AM. The standalone WPF host presented 30 frames and
four on restart. These checks used the published build before installation.
Physical placement, unattended idle activation and a second machine remain
unverified.

## Vertigo

Include the verified `AFTERDRK/AD20/VERTIGO.AD` or its identical
`Vertigo.ad` copy. [Vertigo](research/vertigo.md) ran without a separate
library or bitmap. The normal RGB mailbox carries palette-only updates
and the secondary window mirrors the same UI-owned bitmap.

On December 24 the published and installed x64 SingleFileScr both passed
native verification and offscreen rotation for **29 originals**. The installed
SHA-256 is `C95DE1C427611017E375063C60C8EBB1A4C880676928614BF3D6C86D75E9A4FA`.
The prior Globe build was backed up before replacement. Vertigo presented
eight frames before restart in both runs. After restart the staged build
presented two frames and the installed copy three, with one mirror throughout. CLOSE returned
zero, WEP returned one and all allocations were retired. A two-original
collection exercised Whitney, Mountains, Vertigo and Whitney across
simulated midnight and 6 AM. These checks do not exercise idle activation,
physical monitor placement or a second machine.

## Globe

For [AD20 Globe](research/globe.md), point the collection at a folder
containing these four original inputs. The example follows the Windows 98
extraction layout.

```text
collection/
  AFTERDRK/AD20/GLOBE.AD
  AFTERDRK/BITMAPS/EARTH.BMP
  WINDOWS/AD_RSRC.DLL
  WINDOWS/SYSTEM/WIN87EM.DLL
```

The scanner verifies the [input hashes](milestones/milestone-1.json) and
the runtime checks them again at playback. A missing or altered Earth map
excludes Globe without affecting the other originals. The runtime supplies
a fixed map selection to the guest. Ocuvera needs no new settings.

On December 24 the installed System32 single-file saver passed the native
engine check and offscreen rotation for **28 originals**. Globe presented
eight frames with one mirror and two more after restart, then returned
CLOSE=0 and WEP=1. All 55 global allocations were released. The installed
overnight simulation exercised Whitney, Puzzle, Aquatic Realm and Whitney.
A separate two-original collection using the same build forced the sequence
Whitney, Globe, Clocks and Whitney across simulated midnight and 6 AM.
Physical monitor placement, unattended idle activation and a second machine
remain open.

## Clocks

Include `AFTERDRK/AD20/CLOCKS.AD` or the identical `Clocks.ad` with the two
DLLs shown below. Each original is independently eligible. The [Clocks profile](research/clocks.md)
uses local wall time. The scene adapter and Ocuvera settings are unchanged.

On December 24 the published x64 single-file saver passed the native check
and offscreen playback for **27 originals**. Clocks presented eight frames
with one mirror, rotated to Whitney, restarted for two more frames with its
mirror and shut down with CLOSE=0, WEP=1 and zero live blocks. A separate
two-original collection exercised Whitney → Aquatic Realm → Clocks → Whitney
across simulated overnight boundaries. This verifies selection and shutdown
in the published program. Physical display placement, idle activation and the
second machine remain separate checks.

## Aquatic Realm

In the configured collection, include `AQUA.AD` (or its identical
`Aquatic Realm.ad.dll` copy), `AD_RSRC.DLL` and `WIN87EM.DLL`.
A flat folder works, as does the original import layout below.

```text
collection/
  AFTERDRK/AD20/AQUA.AD
  WINDOWS/AD_RSRC.DLL
  WINDOWS/SYSTEM/WIN87EM.DLL
```

The scan indexes the supported helper filenames and exact hashes before
filtering module eligibility. Missing or mismatched helpers exclude only
dependent originals. The actual files are checked again before guest startup.
The DLLs run in the same guest as AQUA. No host DLL search path is involved.
[The startup and shutdown traces](research/ad-rsrc-investigation.md#the-184-bytes)
document the shared heap, original loading image and fixed controls.

On December 24 the published x64 single-file saver passed the native check
and offscreen playback, rotation to Whitney, restart and awaited shutdown
for all 26 supported originals. Each launch had one passive secondary view
of the primary bitmap. AQUA presented its loading image and completed
with 742 releases, including four during unload, and zero live global
blocks. Simulated overnight transitions returned from the original pool to
Whitney at 06:00. A focused two-original run observed Whitney → Mountains
→ Aquatic Realm → Whitney across the midnight, 03:00 and 06:00 transitions.
Private reports are in `artifacts/aquatic-playback/staged-with-loading/report.json`
and `artifacts/aquatic-playback/staged-pair/report.json`.
This tests published code independently of the installation and idle activation.

## The lifetime invariant

**No replacement guest starts until the previous worker has completed.**

Ocuvera's `IScreensaverScene.StopAsync` defaults to immediate completion for
native scenes. The After Dark scene cancels pacing and awaits its worker. The
existing worker finishes the active bounded guest call, executes CLOSE and any
required DLL WEP from a valid guest stack, and disposes Unicorn.
`PlaybackResult.HasShutdownEvidence` checks that sequence. The EXE report has
a null Wep field because the embedded module ends at CLOSE. Faulted guest execution skips unsafe
guest cleanup but still releases the native engine.

The scene host first unsubscribes rendering, awaits stop, then detaches/disposes
presentation. Windows close after that. The manager serializes rotation with
exit; exit prevents a pending rotation from creating another scene. Mouse/key
and window-close requests enter this awaited path before Application.Shutdown.
Repeated stop requests share completion. Nothing blocks the WPF dispatcher waiting
for a guest, and guest execution never occurs in a render callback.

## Presentation adaptations

- One 640×480 color guest, aspect-preserving nearest-neighbor scaling with black
  unused space. Resize changes the image presentation, not guest memory dimensions.
- As of December 24, `MirroredBitmap` gives every display a view of a
  single live bitmap, including in debug mode. The primary scene owns all
  frame writes. A secondary window has normal input handling and no scene,
  rendering callback or guest. It releases its image after the primary
  completes shutdown. This applies to original modules throughout the day
  and during the overnight schedule. Native scenes keep their own modes.
- Existing fixed profile controls, silent audio policy, and generated white/pattern
  backgrounds remain. The shared runtime owns Win16 services.
- Rainstorm/Zot! intermediate image checkpoints flow through the original worker
  and mailbox. The bounded latest-frame mailbox can drop images if the UI stalls;
  it does not promise every transient frame is presented.

## December 24 shared display acceptance

The monitor policy changed at the owner's request. WPF gives a visual
element one parent, so Ocuvera creates a separate `BitmapView` for each
window. All views reference the same `WriteableBitmap` on the UI thread.
The primary still calls `TryCopyTo` and `WritePixels` once per presented
frame. A second mailbox reader could consume a pending frame before the
first one saw it. Sharing the destination image avoids this race entirely.

The Ocuvera tests use a synthetic three-monitor layout with the primary
listed second. Two equal windows rendered byte-identical images across
two different writes. A portrait view centered the same content with black
margins. Stop retained the mirrors until the single worker finished, then
released their image references. Single-monitor and blanking policies also
ran in the test suite.

The x64 SingleFileScr SHA-256 is
`28F726E933835B0229CA90A9FAC3AD214195614C1A4421D3A39019BA645A1CBC`.
The offscreen diagnostic checks that the primary and every secondary view
reference the same live bitmap. It requires one guest scene, removes all
its views at rotation, checks a fresh bitmap on restart and repeats the
shared-source check across simulated overnight transitions. The report
records the passive view counts as `Mirrors` and `RestartMirrors`.

All 21 Ocuvera tests passed. Both the published and installed System32
executables passed the x64 native check and all 25 original playback tests.
Every original had one mirror on both launches. Rainstorm and Zot! reached
intermediate frames. Installed simulated overnight selection yielded
Whitney → Rose → Wrap Around → Whitney. Private reports are under
`artifacts/mirror-playback/{staged-all,installed-all}/`.
Hardware refresh synchronization and visible placement on physical monitors
remain unmeasured.

## December 23 single-file acceptance with Mountains

The Release x64 SingleFileScr build has SHA-256
`32868BA8B4DB2334A38AE33F0BF39312B455FE5C7181F63297147B1994B47BC8`.
The native probe passed with AX=12 and hook stop/resume. With the configured
collection, all 25 originals passed offscreen WPF playback, rotation to
Whitney, restart and awaited shutdown. Mountains presented eight images,
then two on restart, and returned CLOSE=0 and WEP=1. The two-original test
observed Whitney → Penrose → Mountains → Whitney at simulated local times
23:59, midnight, 03:00 and 06:00. Both reports are under the ignored
`artifacts/mountains-playback/` directory in `staged-all/` and `pair/`.
The [three-minute measurements](research/mountains.md) exercise the shared
worker separately from these short scene checks.

After a separate rehearsal, a one-time PowerShell process waited for the
running saver to exit using `Process.WaitForExit` with a 24-hour timeout.
It superseded the earlier Penrose-only updater. On December 23 at 22:19
Central it verified the selection, backup and build, obtained exclusive
access to `System32\ocuvera.scr`, checked the old hash and wrote the
combined build in place. The installed hash matched the release above.
Native and offscreen checks passed. The ignored `artifacts/mountains-playback/`
folder contains `installed.log` and the `installed/` reports.

A normal System32 session from 22:39 to 23:27 listed all 25 originals
including both new profiles. On December 24 at 02:37 Central a separate
installed recheck passed with System32 as the working directory. Mountains
and Penrose each presented eight frames, restarted with two more and
returned CLOSE=0 and WEP=1. The simulated clock yielded Whitney → Penrose
→ Mountains → Whitney. The actual midnight transition, physical monitor
placement and a second machine remain unverified.

## December 23 single-file acceptance with Penrose

The Release x64 SingleFileScr build has SHA-256
`175840E53E6E622B934E512C7A001568AA8E65B83A471983FD276EC8BF5D017B`.
The native probe returned AX=12 and confirmed hook stop and resume. The
published saver found 24 distinct supported identities under the configured
collection, including two copies of the same AD20 Penrose counted once.
Each original presented at least eight frames, rotated to Whitney, restarted,
presented at least two frames and completed awaited shutdown. The check also
requires balanced guest global allocations. Penrose returned CLOSE=0 and
WEP=1, with 698 allocations and 698 frees in the first run of that report.

The opt-in `--verify-after-dark-playback-offscreen` flag accepts the same
input and output directories as `--verify-after-dark-playback`. It shows
real WPF windows outside the virtual desktop without activation and skips
native topmost placement. Normal screensaver placement stays unchanged.
The two-original test advanced a manager-local clock through 23:59, midnight,
03:00 and 06:00. It observed Whitney → Mondrian → Penrose → Whitney.
The full folder run observed Whitney → Starry Night → Puzzle → Whitney.
The Windows clock and saved settings stayed unchanged.

Local reports are under `artifacts/penrose-playback/final-pair/` and
`artifacts/penrose-playback/staged-all/`. These launches prove the published
binary, including both scene transitions. The [seven-minute run](research/penrose-regions.md)
exercises the library worker separately. The installed saver was running
during deployment. Its file was backed up and a one-time update was queued
for normal exit. The combined Mountains build superseded that pending
update before it ran. An unattended Windows launch
of the new build and physical monitor placement remain unverified.

## December 20 System32 acceptance

The selected x64 `System32\ocuvera.scr` was backed up and replaced in place
with the verified SingleFileScr build. The installed SHA-256 was
`FD86F232BE55D6C13DA21FCAE930C77DECF36029450A58C82B4AB570E02979C4`.
The selection, activation, timeout, security setting and Ocuvera settings
file were unchanged. The installed native probe reported AX=12 and a successful
hook, stop and resume.

The installed process ran with System32 as its working directory and the
configured external collection as input. All 23 distinct originals presented
at least eight images, rotated to Whitney, returned for at least two more
images and completed concurrent stop and advance requests. All returned
CLOSE=0. Each of the 22 DLLs returned WEP=1. Starry Night ended at CLOSE.
Rainstorm and Zot! presented intermediate frames. Seven Ocuvera tests passed.

Private evidence is in `artifacts/five-originals/installed-playback/report.json`
in the After Darker checkout. These were explicit diagnostic launches. The
automatic idle trigger, second machine, physical multi-monitor behavior and
long-term rotation frequency were outside the check.

## Earlier evidence and reproduction

The published LocalAppData `.scr`, started directly from another working directory,
passed the real window/scene/rotation acceptance for **all 18 available supported
originals**. For each: present at least eight images, rotate to native Whitney,
verify clean guest cleanup, rotate back, present again, then race repeated stop
with advance. All returned CLOSE=0/WEP=1 with no retained guest locks or owned GDI/
local-heap allocations. Rainstorm presented an intermediate flash and Zot! presented
seven in the observed first passes. Source-owned tests separately prove ordering
with a deliberately unfinished worker, empty-pool eligibility and bag/exclusion rules.

- After Darker: **357 public tests passed**.
- Ocuvera: **6 public tests passed** with `dotnet run --project tests/Ocuvera.Tests/Ocuvera.Tests.csproj`.
- Local acceptance report/pixels: ignored `artifacts/ocuvera-integration/`.
- Ordinary configured launch (not the acceptance command) selected Magic from
  the saved folder setting. A window-close request completed guest CLOSE/WEP and
  exited the installed process. The local folder setting was added while preserving
  existing settings; Windows screensaver registration was not changed.
- The Ocuvera opt-in `--verify-after-dark-playback <collection> <output-directory>`
  command exercises the installed host and writes a local report and PNGs. Launch
  with direct process creation or the `.exe`; outputs are private original-module media.

This is short playback/rotation proof, not a long-running soak or historical visual
fidelity proof. Physical multi-monitor placement/blanking, second-machine execution,
and the Visual Studio Publish UI remain to be checked. The CLI did exercise the
checked-in publish profile. Twelve milestone selections still lack original-code
runtime support; integration does not make unknown revisions runnable.

**Mechanism to remember:** Ocuvera owns selection and windows; After Darker owns
the guest; copied frames and awaited stop connect them.
