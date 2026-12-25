# Tests and tutorials

The console application and automated tests serve complementary purposes.
Tutorials expose a small, runnable mechanism. Tests preserve its contract as
the implementation grows. Neither replaces the other.

Private tests for [Wrap Around, Rose, Down the Drain, Warp and Starry Night](research/five-originals.md#reproduction)
use `TestLocalFive=true` with the collection root in `AFTER_DARKER_MODULE_DIRECTORY`.
Public tests exercise the new ABI, loader and raster behavior without original files.

[Clocks](research/clocks.md) uses `TestLocalLibraries=true` with `AFTER_DARKER_WIN98`
set to the private collection. Its tests check original hand coordinates across
minute boundaries and midnight independently of whole-frame changes.
[Globe](research/globe.md#verification) uses the same switch and collection.
Its tests check map discovery, guest reads, shutdown and a complete turn,
using each blit destination to isolate the rotating globe from its motion.
[Vertigo](research/vertigo.md#verification) uses this switch to check that
a palette update by itself recolors existing pixels. Its 640×480 test
continues for 11,000 draws to include the late Rectangle path.
[Marbles](research/marbles.md#diagnostic-playback) uses the same switch
and collection. Filter on `MarblesTests` to check the nine DOS requests,
the first ten draws and shutdown at 320×240, 640×480 and 800×600.
The 640×480 full-board test also checks the original `RESTART_ME` return.
[Worker tests](../tests/AfterDarker.Tests/Unit/AfterDarkRestartTests.cs)
check replacement order, cancellation during cleanup and the loop guard
without requiring original files.

## Run the suite

Use the same Windows x64/.NET 10/Visual Studio C++ build prerequisites as the
[tutorials](tutorials.md). From the repository root:

```powershell
dotnet test
```

Useful variants:

```powershell
dotnet test --filter "TestCategory=Unit"
dotnet test --filter "TestCategory=Conformance"
dotnet test --filter "TestCategory=Tutorial"
dotnet test --report-trx
dotnet test --list-tests
```

The project is `tests/AfterDarker.Tests`. MSTest provides named assertions and
data-driven cases. `global.json` selects Microsoft.Testing.Platform for .NET
10's `dotnet test`; use MTP arguments rather than legacy VSTest switches.
TRX results are written under the ignored `TestResults/` directory.

In Visual Studio, select **AfterDarker.Tutorials** for lessons or **AfterDarker.Wpf** for the live window.
Use **Test > Test Explorer** for automated tests, with a Visual Studio version
that supports .NET 10 and Microsoft.Testing.Platform. CLI discovery/execution
is verified; an interactive Test Explorer session remains a manual check.

## Current coverage

| Category | Cases | What is established |
| --- | ---: | --- |
| Unit | 214 | Profile instruction limits, descriptor/frame layout, NE metadata/SDK plans/relocations, host record fields, lock lifetime, DOS date/time packing, invalid-input rejection, lossless PNG encoding, ring retention, reusable pixel buffers, initial-image ownership/validation, monotonic timing, pacing, concurrent latest-frame transfer, pen ownership/capacity, supported-file rejection, local-heap identity, locking, fragmentation, growth, reuse and bounds; intermediate image matching, ownership and bounds |
| Conformance | 168 | Actual Unicorn execution: arithmetic, near/far calls, imported-call marshaling/results/cleanup, guest dereferences of locked blocks, protected-mode DOS interrupt stop/resume, bounded failures, rectangle and pen/line ABIs, and software rectangles compared with native Windows PatBlt, bounded interrupt history with per-call budgets, and 1,500 line cases compared with native GDI, plus explicit startup-register and checked stack-frame contracts, by-value POINT arguments, stock black-pen lookup, unused Fade Away import guards, local-heap implicit DS, guest writes, unsigned allocation failure and Pascal cleanup; shared GetCurrentTime/GetTickCount DWORD clock and bounded larger service budgets, fixed global blocks, selector reuse, exhaustion and guest page bounds, polygon regions, frames, coordinate conversion, open line paths, counted status text, input polls and DC-local fill mode |
| Tutorial | 12 | Five CPU/heap lessons, NE inspection, and six relocation report/step/cancel/file-path checks using generated input |
| Other public tests | 20 | ScrollDC behavior and native comparisons, catalog discovery, artifact selection and engine probe |
| **Default total** | **414** | All passing on the current Windows x64 development host. No Watcom or private file required. |
| Toolchain (opt-in) | 12 | Three real-DLL metadata cases plus nine startup/export/exit execution, ABI, failure, mutation, trace, and console checks |
| **Default plus Watcom** | **426** | Includes rebuilding the project-owned Win16 fixture |
| LocalModule (opt-in) | 34 | Original initialization plus deterministic 30-frame capture, 180-frame removal path, slower timing gate, capture-budget failure, eight session lifetime/state/failure cases, and six retention/buffer cases including 5,000 draws; live timing, CLOSE/WEP, failure, cancellation and restart |
| LocalSpiralGyra (opt-in) | 7 | Original colored line rendering, five speeds, independent deterministic guests, pen reuse and CLOSE/WEP |
| LocalRainstorm (opt-in) | 9 | 300 draws with unchanged instruction count, exact intermediate flash pixels at three sizes, 452 deterministic draws through two flashes, cancellation during a live flash, dimension extremes, cleanup and exact-artifact rejection |
| LocalFadeAway (opt-in) | 7 | Original Radar completion at five sizes, white restart, deterministic guests, idle/BLANK after completion, cleanup and artifact rejection |
| LocalLasers (opt-in) | 6 | Local-heap growth, 1,100 draws including regeneration, independent guests, dimensions, cleanup and artifact rejection |
| LocalMagic (opt-in) | 6 | 1,700 draws through history/motion/color wraps, independent deterministic guests, dimension bounds, heap/pen cleanup and artifact rejection |
| LocalStringTheory (opt-in) | 6 | 1,500 draws through group history, motion and color cycles, independent guests, dimensions and heap/pen cleanup |
| LocalZot (opt-in) | 9 | 30 timed strikes, fixed-block ABI, strict clock boundary, independent intermediate images, dimensions/seeds, cleanup, cancellation and callback reentry rejection |
| LocalHardRain (opt-in) | 6 | 1,000 draws with per-record growth/regeneration checks, both pen widths, independent guests, dimension extremes, cleanup and artifact rejection |
| LocalShapes (opt-in) | 6 | 1,000 original random shape/color/bounds decisions, independent guests, dimension guards, brush cleanup and artifact rejection |
| LocalSpheres (opt-in) | 6 | 3,401 original shading bands, 100-sphere clear and continuation, independent guests, dimensions, brush cleanup and artifact rejection |
| LocalStainedGlass (opt-in) | 7 | 2,000 draws through all ten new imports, varied seeds/sizes, independent guests, object/heap cleanup and artifact rejection |
| LocalGravity (opt-in) | 7 | 1,000 silent original draws, varied sizes/seeds, independent bitmaps, advancing live time, input rejection and bitmap/DC/sound cleanup |
| LocalBitmapFamily (opt-in) | 20 | Four original modules: 600 draws each, size/seed variation, live timing, independent guests, input rejection, bitmap/DC/region cleanup |
| LocalPuzzle (opt-in) | 4 | Original ScrollDC guest output and bounded shutdown at four sizes |
| LocalFive (opt-in) | 8 | Wrap Around, Rose, Down the Drain, Warp and Starry Night playback |
| LocalPenrose (opt-in) | 13 | Fixed global heap, first changing frame, all tile styles, region use, stop during layout and shutdown at three sizes |
| PenroseSoak (opt-in) | 3 | 12,000 and 6,000 deterministic draws plus a seven-minute live worker run |
| LocalMountains (opt-in) | 3 | Repeated terrain at two sizes and a three-minute live worker run |
| **Default plus all local module suites** | **581** | Count excluding Watcom and the readiness probe. The Mountains integration exercised the default suite, LocalBitmapFamily, LocalPenrose and LocalMountains (450 cases). |

Hard Rain adds five public unit cases for pen/brush selection, width handling,
ellipse clipping/empty/reversed bounds and signed-coordinate extremes. Three
gateway cases verify Ellipse's real x86 ABI and failure guards; its formerly
unsupported Fade Away import case is removed. Two raster cases measure both pen
widths across 24 ring radii against native Windows. Ellipses have a documented
one-pixel neighborhood bound for these sizes, not the pixel-exact comparison used
for existing lines and rectangles. This is a net increase of nine public cases.

Shapes adds three unit cases for brushes and null pens, five gateway cases for
brush creation and selected geometry, and two native rectangle comparisons
(110 bounds each). Its formerly unsupported Rectangle case is removed, a net
increase of nine public cases. The existing PatBlt tests remain unchanged.

Stained Glass adds five unit cases and nine conformance cases: per-DC origins,
ROP2, explicit brushes, hollow interiors, pixels, overlap-safe SRCCOPY and guest
RECT mutation. Actual x86 calls exercise all ten new services and their far-call
ABI. Native comparisons verify exact pixels for the tested one-pixel/brush/copy
operations; wider line/ellipse edges have a measured approximation boundary.
No private AD bytes are needed for these 14 public cases.

Gravity adds four unit and eight conformance cases: separate DC/bitmap ownership,
single-DC selection, pool/byte limits, unsigned allocation sizes, signed PATCOPY,
all seven named sound-helper signatures and their null/failure replies. Native
comparisons verify three bitmap operations with clipping/origins/self-copy,
PATCOPY bounds and DeleteObject's DC alias retaining bitmap pixels. These 12
public cases use source-owned fixtures. Audio decoding/playback is not implemented.

Conformance tests use the native engine and a test-only Windows GDI raster oracle; they are not isolated unit tests or a
mock of Unicorn. Categories make the distinction explicit. All fixtures are
generated code/bytes in the default and Toolchain suites. Only explicitly enabled
original-module categories read private files supplied by environment variable.

Tests create and close their own engines and run serially for now. Guest runs
retain their instruction/time limits. No native state is shared between tests.

The decoder supports same-privilege far returns with word arguments. It is not
a general Win16 ABI decoder: the four drawing signatures now decode checked
far pointers and signed coordinates, and PtInRect decodes a by-value POINT. Other by-value structures, privilege
transitions, and wrapping stacks still need separate designs and tests when required.
The initialization gateway now tests far-pointer and DWORD returns in DX:AX.
Descriptor encoding tests establish bytes, not CPU enforcement of limits.

## Optional local Mondrian tests

Original-module initialization is a separate opt-in, independent of Watcom:

```powershell
$env:AFTER_DARKER_MONDRIAN = (Resolve-Path ad/Mondrian.ad).Path
dotnet test -p:TestLocalMondrian=true
dotnet test -p:TestLocalMondrian=true -p:BuildWin16Fixture=true
```

LocalModule tests are excluded from compilation by default. Opting in requires
the environment variable and the analyzed file hash; missing inputs fail rather
than silently skipping. Files are read in place, not copied into build outputs.
The public `Win16ImportGatewayTests` and `DosInterruptTests` exercise the same
handlers and native boundaries with original tiny guest programs. The private
tests establish actual initialization and bounded original drawing, including
repeatable pixel hashes, balanced calls, a rectangle-removal path, and exhausted
capture budgets. They do not establish general Win16 support or historical pixel
fidelity. Public drawing tests check signed coordinates, invalid pointers/handles,
void/word returns, Pascal cleanup, clipping, backwards extents, and inversion
restoration. PNG tests cover dimensions, scanlines, colors and invalid input.

## Optional compiler-built fixture

The [Hello42 Win16 DLL](../tests/fixtures/win16/hello42/README.md) exercises the
NE reader against real compiler output, independently of the hand-generated
metadata fixtures. With the [pinned Watcom installation](watcom-toolchain.md):

```powershell
dotnet test -p:BuildWin16Fixture=true
dotnet test -p:BuildWin16Fixture=true --filter "TestCategory=Toolchain"
```

This builds the DLL and adds 12 `Toolchain` cases, for 297 passing cases in
the combined suite. Three check metadata; nine exercise tutorial 06, including
real startup/HELLOWORLD/WEP execution, AX and guest stores, different caller/DLL
DS, import argument order and cleanup, DX:AX returns, initialization failure,
bad selector rejection, the error gateway, instruction bounds, and tracing.
Changing the compiled return constant to 77 produces 77 in both register and
memory; the host does not manufacture the expected result. The source and build
instructions are tracked; outputs live in ignored `artifacts/`. Default runs
remain compiler-free with 285 cases. Do not pass `--no-build` when changing this
opt-in property, since it changes which tests are compiled.

`NeLoadPlanTests` adds 17 pure unit cases using generated metadata bytes, so
chain safety and unsupported-input rejection can be tested without an emulator
or Watcom. The opt-in `Toolchain` category now includes native execution as
well as file inspection. Its LocalInit behavior checks the reservation and can inject failure. The
fixture does not call LocalAlloc; separate heap tests establish allocation behavior.
No general Windows allocator or MessageBox implementation is claimed.

Tutorial 07 adds 22 `NeInternalRelocationTests` cases and six
`RelocationTutorialTests` cases. These use a small original three-segment NE
fixture shared with the lesson. Tests distinguish moving a segment's linear
base from changing its selector, check non-exported entry targets and data
allocation tails, verify observer evidence, and reject invalid targets/chains.
Console tests cover default, explicit/prompted files, stepping, cancellation,
and read-only source preservation. Private Mondrian verification is recorded
as an integration observation in current status, not a public test dependency.

## Relationship to the lessons

```text
AfterDarker.Core
    descriptors + far Pascal frames + typed NE metadata + SDK call plan (no Unicorn dependency)
        ^                         ^
        |                         |
AfterDarker.Tutorials         unit tests
    Run() -> Execute()            |
               |                  |
               +---- observations -> conformance tests
    Run() ------------------------> tutorial smoke tests
```

`Execute()` is still in each lesson beside its annotated machine code and
emulator operations. It returns actual register/memory observations; it does
not return precomputed expectations. `Run()` supplies console narration and
checks the original example. Tests assert those observations with independent
expected values and can exercise additional inputs without parsing stdout.

Two existing mechanisms were extracted into the shared library:

- [`SegmentDescriptor16`](../src/AfterDarker.Core/X86/SegmentDescriptor16.cs)
  replaces the duplicate encoder in lessons 03 and 04.
- [`FarPascalWordFrame`](../src/AfterDarker.Core/Win16/FarPascalWordFrame.cs)
  extracts lesson 04's return/argument decoding and cleanup arithmetic.

Tutorial 05 adds `NeReader` and its typed metadata model to Core, plus a separate
`AfterDarkCallPlan` for the external SDK convention. Tests generate a complete
small metadata fixture in source: fixed/movable/constant entries, an unused
ordinal, named and ordinal imports, numeric and named resources, and a
zero-filled segment. Mutations check truncated structures, bad indices,
overflowing offsets, invalid markers/alignment, and unsupported variants.
Report tests distinguish facts from ABI assumptions and escape control bytes.
These tests never open `ad/`, execute fixture bytes, or require new packages.

The tests include a subtraction handler because addition cannot discriminate
swapped arguments. Return-value cases exercise both signed word extremes.
A throwing handler verifies exception propagation followed by a successful
fresh run; it is not a native memory-leak measurement.

Temporary mutation checks confirmed the suite is discriminating:

- Popping only IP/CS while omitting argument cleanup failed two unit cases.
- Replacing guest `RETF` with `RET` failed the conformance test: final SP was
  `0x0FFE` instead of `0x1000`.

Both mutations were restored before final verification.

## Adding Windows API tests later

For each API we implement, add focused tests around its actual contract:

1. Test the managed handler's state and behavior without a CPU where possible.
2. Test its guest ABI: argument order/width/signedness, pointer and handle
   validation, return registers, memory effects, and stack cleanup.
3. Add a tiny guest program when crossing the emulator boundary is part of
   what must be proven. Include relevant failure paths, not only success.
4. Add or update an educational lesson when it introduces a useful new concept.

Future API handlers belong in runtime code referenced by tests and tutorials.
The current test references to the tutorials reuse these foundational guest
programs; they do not make the console project the future home of Win16 APIs.
There is no placeholder implementation or claimed test coverage for APIs we
have not implemented yet.

## Runner and native-engine setup

MSTest.Sdk **4.4.1** and Microsoft.Testing.Platform **2.4.1** are test-only
dependencies, licensed MIT. The SDK version is pinned in the test project;
the resolved dependency graph is in `packages.lock.json`. The extension profile
is `None` with TRX reporting explicitly enabled; no coverage/mock library is
needed for this milestone. Core adds no external dependency, and the tutorials
do not reference MSTest. See Microsoft's [MSTest SDK configuration](https://learn.microsoft.com/en-us/dotnet/core/testing/unit-testing-mstest-sdk)
and [dotnet test modes](https://learn.microsoft.com/en-us/dotnet/core/testing/unit-testing-with-dotnet-test).

The test project builds its own executable. This matters because the existing
Unicorn/Windows CFG issue also applies to tests. The build script now permits
exactly two executable names, each within its own output directory:

- `src/AfterDarker.Tutorials/bin/**/AfterDarker.Tutorials.exe`
- `tests/AfterDarker.Tests/bin/**/AfterDarker.Tests.exe`

It applies the same `/GUARD:NO` workaround to these generated apphosts only.
MTP's verified `dotnet test` path launches the configured executable. It does
not patch `dotnet.exe`, an installed test host, or Windows policy. This remains
a process-level compatibility tradeoff, not a resolved distribution strategy.
Do not run the test DLL with `dotnet AfterDarker.Tests.dll`; that uses the shared
host whose CFG setting we deliberately leave alone.

## Actual WPF acceptance

The [player guide](wpf-player.md#local-acceptance-run) describes the opt-in
`--smoke` mode. The `--smoke-intermediate` variant requires presentation of an
image captured inside DRAWFRAME, allowing Rainstorm's flash to be verified
instead of stopping after the first 30 ordinary rain images.
It drives the real dispatcher/WriteableBitmap and validates RGB
readback, then Stop, fresh Run and Closing while playback is active. Both guest
shutdowns must finish CLOSE/WEP with no outstanding locks. Its local PNG/report
artifacts are ignored and require the private analyzed module. This supplements
the test suite; it is not counted as a unit test or an interactive F5 observation.

## Optional local Spiral Gyra tests

```powershell
$env:AFTER_DARKER_SPIRAL_GYRA = (Resolve-Path 'ad/Spiral Gyra.ad').Path
dotnet test -p:TestLocalSpiralGyra=true
# Compiler, Mondrian and Spiral suites together (312 cases):
$env:AFTER_DARKER_MONDRIAN = (Resolve-Path ad/Mondrian.ad).Path
dotnet test -p:TestLocalSpiralGyra=true -p:TestLocalMondrian=true -p:BuildWin16Fixture=true
```

Spiral tests are excluded unless explicitly enabled and never copy the original
file into outputs. A missing/wrong artifact fails rather than silently skipping.
The WPF smoke mode also accepts a final optional second-module path to test
switching during playback; it always tests rejection of unsupported content
without stopping the active guest. The native file picker remains a manual check.

## Readability refactor verification

The shared gateway tests now live in `Win16ImportGatewayTests.cs` and instantiate
`Win16ImportGateway` directly, exactly as the session does. Three additional
`Win16CallingConventionTests` prove startup inputs, non-mutating stack reads,
far-return cleanup and invalid-frame rejection. See the
[runtime code map](runtime-code-map.md) to navigate these boundaries.

The readability pass preserves original-module state/pixel checks and the
1,500-case native GDI comparison. XML documentation is emitted for Core and
Runtime consumers; documentation references are compiler-checked.

## Optional local Rainstorm tests

```powershell
$env:AFTER_DARKER_RAINSTORM = (Resolve-Path ad/Rainstorm.ad).Path
dotnet test -p:TestLocalRainstorm=true --filter "TestCategory=LocalRainstorm"
# Compiler, Mondrian, Spiral and Rainstorm (321 cases), with the other module variables also set:
dotnet test -p:TestLocalRainstorm=true -p:TestLocalSpiralGyra=true -p:TestLocalMondrian=true -p:BuildWin16Fixture=true
```

The nine cases are excluded from default compilation and never copy the original
module into outputs. Missing/wrong input fails explicitly. The 300-draw case
reaches the lightning countdown, verifies 15,600 point tests and two inversions,
checks the unchanged guest instruction count, bounded diagnostics and pen
lifetime, and completes CLOSE/WEP. Three sizes (1x1, 321x239, 2048x2048) verify
that draw 226 exposes the exact inverted image. Independent guests match through
two flashes, and cancellation during a live flash still restores the image and
completes cleanup. Other cases exercise dimension bounds and artifact rejection.
Nineteen public cases from the initial increment cover PtInRect geometry/ABI and
stock-pen behavior without needing any original module. See the
[Rainstorm notes](research/rainstorm-execution.md) for the explicit 80-ms
presentation policy and actual WPF acceptance commands.

## Optional local Fade Away tests

```powershell
$env:AFTER_DARKER_FADE_AWAY = (Resolve-Path 'ad/Fade Away.ad').Path
dotnet test -p:TestLocalFadeAway=true --filter "TestCategory=LocalFadeAway"
# Suites through Fade Away (328 cases), with the other three module variables also set:
dotnet test -p:BuildWin16Fixture=true -p:TestLocalMondrian=true -p:TestLocalSpiralGyra=true -p:TestLocalRainstorm=true -p:TestLocalFadeAway=true
```

These seven cases use the supplied private module in place, with no copy into
outputs. Radar's two passes and final black fill are checked through completion
at five sizes, including odd dimensions and both supported extremes. Later draws
and BLANK must leave the image black; a fresh guest must start white again.
The native API surface is unchanged: three public conformance cases verify that
unused Ellipse/Rectangle/PatBlt imports remain guarded. Three unit cases verify
owned initial RGB copies, mutation/revision behavior and invalid-size rejection.
See the [Fade Away execution notes](research/fade-away-execution.md) for the
fixed effect, future desktop-image boundary and standalone WPF acceptance.


## Optional Mountains tests

The [gateway cases](../tests/AfterDarker.Tests/Conformance/MountainsGatewayTests.cs)
run by default with generated guests. To exercise the [original module](research/mountains.md)
through the production registry, run the following from this checkout.

```powershell
$env:AFTER_DARKER_MOUNTAINS = (Resolve-Path 'ad/windows98-2026-09-20/AFTERDRK/AD20/MOUNTAIN.AD').Path
dotnet test --project tests/AfterDarker.Tests/AfterDarker.Tests.csproj -c Release -p:TestLocalMountains=true --filter 'TestCategory=LocalMountains' --report-trx
```

The [three tests](../tests/AfterDarker.Tests/LocalMountains/MountainsTests.cs)
include two 3,600-draw sessions and three minutes of live playback. Set
`AFTER_DARKER_MOUNTAINS_CAPTURE` to a private directory to save PNGs of the
status line and settled landscapes from the deterministic sessions.

## Fixed global heap and optional Penrose tests

The public conformance suite exercises selector and byte exhaustion, guest
access to page padding, selector reuse, Pascal results and host ownership.
Run the [original-module test](../tests/AfterDarker.Tests/LocalPenrose/PenroseHeapTests.cs)
with the privately supplied AD20 file.

```powershell
$env:AFTER_DARKER_PENROSE = (Resolve-Path 'ad/windows98-2026-09-20/AFTERDRK/AD20/PENROSE.AD').Path
dotnet test --project tests/AfterDarker.Tests/AfterDarker.Tests.csproj -c Release -p:TestLocalPenrose=true --filter 'TestCategory=LocalPenrose'
dotnet test --project tests/AfterDarker.Tests/AfterDarker.Tests.csproj -c Release -p:TestLocalPenroseSoak=true --filter 'TestCategory=PenroseSoak' --report-trx
```

The production profile uses RGB24, BLANK=11, a host drawing region
and validated x87 retention. Four heap
cases use controls 5/0/0/0. The eight image cases cover tile values 0–4
for 100 draws each at 320×240 and Random (5) for 1,200 draws at each of
320×240, 640×480 and 800×600. Set
`AFTER_DARKER_PENROSE_CAPTURE` to a private output folder for PNGs of
the first changed draw and every 25th draw. The cancellation case uses a
deterministic guest clock with the paced worker. It requests stop at the
750th DRAWFRAME allocation and verifies that draw 125 finishes before cleanup.
The [longer tests](../tests/AfterDarker.Tests/LocalPenrose/PenroseSoakTests.cs)
exercise the production registry and live player independently. TRX output
records [instruction peaks and observed times](research/penrose-regions.md).

## Local heap and optional Lasers tests

Tutorial 10 and the public heap tests require no original AD file. They use
`Win16LocalHeap` directly for allocator invariants and the real gateway for
DS ownership, Pascal frames, unsigned sizes, return registers and guest writes.
See [the memory ownership walkthrough](win16-local-heap.md).

```powershell
dotnet run --project src/AfterDarker.Tutorials --no-launch-profile -- 10
dotnet test --filter "FullyQualifiedName~LocalHeap"
$env:AFTER_DARKER_LASERS = (Resolve-Path ad/Lasers.ad).Path
dotnet test -p:TestLocalLasers=true --filter TestCategory=LocalLasers
```

`TestLocalLasers=true` compiles six private integration cases. The module is
read in place, never copied into test output. The 334-case run through Lasers uses
`BuildWin16Fixture`, `TestLocalMondrian`, `TestLocalSpiralGyra`,
`TestLocalRainstorm`, `TestLocalFadeAway`, and `TestLocalLasers`, all set to true,
with the corresponding `AFTER_DARKER_*` environment variables set as shown
above and in the earlier sections. The public suite alone has 285 cases.

## Optional Magic tests

```powershell
$env:AFTER_DARKER_MAGIC = (Resolve-Path ad/Magic.ad).Path
dotnet test -p:TestLocalMagic=true --filter TestCategory=LocalMagic --report-trx
```

`TestLocalMagic=true` compiles six private cases; the module is read in place.
They verify the guest's history index, velocity-change counter and color index
on every one of 1,700 draws, plus independent guests, three dimension cases
and clean shutdown even without drawing. See [the evidence](research/magic-execution.md).
No new public API behavior is introduced; the existing public heap and
pen/gateway conformance tests cover the reused services.

For the **340-case** regression through Magic, add `TestLocalMagic=true` to the six
opt-ins above and set `AFTER_DARKER_MAGIC` alongside their environment variables.


## Optional String Theory and Zot! tests

```powershell
$env:AFTER_DARKER_STRING_THEORY = (Resolve-Path 'ad/String Theory.ad').Path
$env:AFTER_DARKER_ZOT = (Resolve-Path 'ad/Zot!.ad').Path
dotnet test -p:TestLocalStringTheory=true --filter TestCategory=LocalStringTheory --report-trx
dotnet test -p:TestLocalZot=true --filter TestCategory=LocalZot --report-trx
```

These folders are excluded from default compilation. The six String Theory
cases check every observed history/motion/color value over 1,500 draws,
independent guests and boundary dimensions. Zot!'s nine cases include 30 forced
strikes, fixed allocation/import traces, strict deadline equality, independent
intermediate-image hashes, varied dimensions/seeds, and cancellation while a
lit image is published. Callback reentry attempts must fail without corrupting
the active guest. Both modules must complete CLOSE/WEP with no allocations,
locks or owned pens. Missing/wrong private artifacts fail explicitly.

Six additional public cases need no private input: two check the clock alias's
real far-call ABI including DWORD wrap, one checks bounded larger service budgets,
and three check intermediate image matching, copied ownership and visit/hold bounds.
The normal `dotnet test` command remains **285 cases**, with no compiler or AD file.

For the complete **407-case** regression:

```powershell
$env:AFTER_DARKER_MONDRIAN = (Resolve-Path ad/Mondrian.ad).Path
$env:AFTER_DARKER_SPIRAL_GYRA = (Resolve-Path 'ad/Spiral Gyra.ad').Path
$env:AFTER_DARKER_RAINSTORM = (Resolve-Path ad/Rainstorm.ad).Path
$env:AFTER_DARKER_FADE_AWAY = (Resolve-Path 'ad/Fade Away.ad').Path
$env:AFTER_DARKER_LASERS = (Resolve-Path ad/Lasers.ad).Path
$env:AFTER_DARKER_MAGIC = (Resolve-Path ad/Magic.ad).Path
$env:AFTER_DARKER_STRING_THEORY = (Resolve-Path 'ad/String Theory.ad').Path
$env:AFTER_DARKER_ZOT = (Resolve-Path 'ad/Zot!.ad').Path
$env:AFTER_DARKER_HARD_RAIN = (Resolve-Path 'ad/Hard Rain.ad').Path
$env:AFTER_DARKER_SHAPES = (Resolve-Path ad/Shapes.ad).Path
$env:AFTER_DARKER_STAINED_GLASS = (Resolve-Path 'ad/Stained Glass.ad').Path
$env:AFTER_DARKER_GRAVITY = (Resolve-Path ad/Gravity.ad).Path
$env:AFTER_DARKER_MODULE_DIRECTORY = (Resolve-Path ad).Path
dotnet test -p:BuildWin16Fixture=true -p:TestLocalMondrian=true -p:TestLocalSpiralGyra=true -p:TestLocalRainstorm=true -p:TestLocalFadeAway=true -p:TestLocalLasers=true -p:TestLocalMagic=true -p:TestLocalStringTheory=true -p:TestLocalZot=true -p:TestLocalHardRain=true -p:TestLocalShapes=true -p:TestLocalStainedGlass=true -p:TestLocalGravity=true -p:TestLocalBitmapFamily=true --report-trx
```

See the [String Theory evidence](research/string-theory-execution.md) and
[Zot! presentation/heap evidence](research/zot-execution.md). WPF acceptance
passed each module alone and switching both ways. Those actual-window runs
are separate from the 407 automated test cases.

## Optional Hard Rain tests

```powershell
$env:AFTER_DARKER_HARD_RAIN = (Resolve-Path 'ad/Hard Rain.ad').Path
dotnet test -p:TestLocalHardRain=true --filter TestCategory=LocalHardRain --report-trx
```

The six cases are excluded unless explicitly enabled and read the original file
in place. They verify every next-drop index and radius update across 1,000 draws,
both pen widths, erasure/regeneration, independent guests, 1x1/321x239/2048x2048
surfaces and CLOSE/WEP with no owned pens or allocations. Unknown artifact hashes
are rejected before execution. The fixed profile's square-pixel aspect fields
are exercised by the original integer radius calculation on every draw.
See [the full proof and raster limit](research/hard-rain-execution.md).

## Optional Shapes tests and preview capture

```powershell
$env:AFTER_DARKER_SHAPES = (Resolve-Path ad/Shapes.ad).Path
dotnet test -p:TestLocalShapes=true --filter TestCategory=LocalShapes --report-trx
```

These six cases validate 1,000 original random color/shape/coordinate decisions,
independent guests, 5x5/321x239/2048x2048 dimensions, rejected unsafe inputs and
balanced brush ownership through CLOSE/WEP. The default suite needs no module.
To also save the first 120 draw results, set `AFTER_DARKER_SHAPES_CAPTURE` to an
ignored output directory such as `artifacts/shapes/frames` before this command.
See [the direct-RGB policy, observations and preview pacing](research/shapes-execution.md).

## Optional Stained Glass tests and captures

```powershell
$env:AFTER_DARKER_STAINED_GLASS = (Resolve-Path 'ad/Stained Glass.ad').Path
dotnet test -p:TestLocalStainedGlass=true --filter TestCategory=LocalStainedGlass --report-trx
```

Seven cases cover 2,000 draws through the new imports, four additional seed/size
combinations, independent sessions, rejected dimensions/artifacts and CLOSE/WEP
with no owned objects, allocations or locks. To save every hundredth image from
the 2,000-draw test, set `AFTER_DARKER_STAINED_GLASS_CAPTURE` to an absolute path
under ignored `artifacts/`. The [execution guide](research/stained-glass-execution.md)
records the fixed color controls, API signatures and exact-versus-approximate
native raster comparisons. StretchBlt remains guarded and unexercised.

## Optional Gravity tests and captures

```powershell
$env:AFTER_DARKER_GRAVITY = (Resolve-Path ad/Gravity.ad).Path
dotnet test -p:TestLocalGravity=true --filter TestCategory=LocalGravity --report-trx
```

Seven private cases cover the original four-ball profile, silent sound-helper
failure path, 1,000 draws, varied sizes/seeds, independent guests, an advancing
live clock and invalid inputs. Every completed draw releases temporary memory
DCs; shutdown must release the retained bitmap as well as all existing resource
kinds. The file is read in place and never copied into outputs. Set
`AFTER_DARKER_GRAVITY_CAPTURE` to an absolute ignored directory to save every
tenth draw from the 1,000-draw case. See [Gravity's guide](research/gravity-execution.md)
for source signatures, masks, limits and actual WPF acceptance. Finite tests
establish bounded execution and observed pixels, not general audio or Win16 support.

## Optional bitmap-family tests and resource lesson

```powershell
$env:AFTER_DARKER_MODULE_DIRECTORY = (Resolve-Path ad).Path
# Optional: six captures per module from each 600-draw case.
$env:AFTER_DARKER_BITMAP_CAPTURE = Join-Path $PWD artifacts/bitmap-family/frames
dotnet test -p:TestLocalBitmapFamily=true --filter TestCategory=LocalBitmapFamily --report-trx

# Resource inspection and PNG decoding, without executing the original module:
dotnet run --project src/AfterDarker.Tutorials --no-launch-profile -- 11 "ad/Nocturnes.ad" artifacts/nocturnes-resources
```

Twenty private cases cover Can of Worms, GeoBounce, Nocturnes and Punch Out:
600 deterministic draws each; minimum/odd/maximum-width dimensions and changed
seed; an advancing live clock at 640×480; independent guests and unrelated
speed settings; invalid dimensions and changed hashes. Every successful
shutdown must free regions as well as all earlier object/heap/lock types.
Files are read from the local directory and never copied to build output.

Forty-four new public cases cover generated DIBs and alias records, malformed
resource bounds, typed tutorial output, copied clipping and source/destination
clip separation, region capacity, monochrome-source color expansion, Polygon
coverage, and real synthetic x86 calls through the nine added import ABIs.
The two polygon samples and rectangular clipping/SRCPAINT match modern GDI
exactly. The elliptic clip comparison records its explicit boundary tolerance;
it is not a historical-pixel-fidelity assertion. See the
[resource walkthrough](ne-bitmap-resources.md) and
[four-module evidence](research/bitmap-module-family.md).

## Optional collection readiness research

`dotnet build tests/AfterDarker.Tests -p:AuditLocalModules=true` includes the
report-producing probe in `tools/ModuleReadinessProbe.cs`. Run it through
`tools/audit-local-modules.py`, which isolates each module in its own process
and enforces a wall-clock watchdog. Normal builds exclude this research source.
Passing the probe test means a report was written; module failures are fields
in that report, not compatibility-test assertions. See the
[collection audit](research/windows98-readiness-audit.md) for commands, bounds,
captured outcomes and the distinction from supported-profile integration tests.

## Puzzle and hand rolled scrolling

Public tests execute synthetic x86 CopyRect/UnionRect/ScrollDC calls and verify
signed words, far pointers, aliases, return registers, stack cleanup and output
write protection before pixel mutation. `ScrollingTests` verifies overlapping
movement, rectangular DC clips and explicit unsupported regions.
`ScrollingRasterTests` compares 459 geometry/origin combinations with the
existing test-only Windows GDI oracle. Production playback does not call it.

Four private cases run Puzzle at three seeded 600-draw sizes and the maximum
2048x2048 surface. Enable them with your own supported file:

```powershell
$env:AFTER_DARKER_PUZZLE = 'path/to/PUZZLE.AD'
dotnet test --project tests/AfterDarker.Tests -p:TestLocalPuzzle=true
```

Lesson 12 captures 1,800 draws; see [Puzzle verification](research/puzzle-execution.md).
Historical native comparison results and their limits are preserved in
[the decision record](research/native-gdi-spike-decision.md).

## Optional Spheres tests and preview capture

```powershell
$env:AFTER_DARKER_SPHERES = (Resolve-Path ad/windows98-2026-09-20/AFTERDRK/AD30/SPHERES.AD).Path
$env:AFTER_DARKER_SPHERES_CAPTURE = Join-Path $PWD artifacts/spheres/captures
# Public suite plus six local cases; omit CAPTURE when images are unnecessary.
dotnet test --project tests/AfterDarker.Tests -p:TestLocalSpheres=true --report-trx
```

September 28 verification: 359 passed, zero failures/skips. The [Spheres execution
record](research/spheres-execution.md) documents the shading cycle, PRIMARY_PAL
adaptation, captured draws and WPF smoke command. No private module is copied
into build/test output; captures remain under ignored artifacts.
