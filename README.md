# After Darker

After Darker is an experimental compatibility layer for running original
16-bit Windows After Dark screensaver modules inside a modern 64-bit
application.

The project asks a deliberately narrow question:

> How little of Windows 3.1 do we need to recreate for an original After Dark
> module to load, execute, call Win16 GDI, and draw into a surface owned by a
> modern application?

The intended answer is not a complete virtual machine. It is a small,
inspectable runtime:

```text
                    Modern 64-bit application
                              |
                  frame presentation and controls
                              |
                    After Dark host contract
                              |
          +-------------------+-------------------+
          |                                       |
    Win16 API shims                         software surface
  KERNEL / USER / GDI                    pixels and GDI state
          |
       import gateway
          |
  NE loader + segmented x86 execution
          |
      original .AD module
```

## Why this is feasible

After Dark modules are DLL-like Win16 New Executable (`NE`) programs. After
Dark owns the window and calls a small module dispatcher while supplying a
Win16 GDI device context. The module performs ordinary imported GDI operations
such as creating pens, selecting objects, moving the current point, drawing
lines, setting pixels, and manipulating regions.

That gives the project a useful boundary: emulate the CPU and the subset of
Win16 actually used by target modules, then translate their HDC operations into
modern pixels. We do not need to boot DOS, install Windows 3.1, or reproduce an
entire desktop.

## Run the live window

Set **AfterDarker.Wpf** as the startup project and press F5. It finds your local
`ad/Mondrian.ad` automatically. Use **File > Load AD file…** to play
**Mondrian**, **Spiral Gyra**, **Rainstorm**, **Fade Away**, **Lasers**, **Magic**,
**String Theory**, **Zot!**, **Hard Rain**, **Shapes**, **Spheres**, **Stained Glass**, **Gravity**,
**Can of Worms**, **GeoBounce**, **Nocturnes**, **Punch Out**, or **Puzzle**, or switch between
them while running. See the [WPF player guide](docs/wpf-player.md)
for controls, command-line launch and the original-code execution boundary.

To install the player under your user account, use the **LocalAppData** Visual
Studio publish profile. See [publishing and the Ocuvera native-engine check](docs/localappdata-publishing.md).

## Ocuvera Toasters integration

The Ocuvera collection now includes **After Dark (original modules)**. Configure
an external AD folder once; Ocuvera chooses this entry alongside its native scenes,
then chooses a supported original internally. All 29 current profiles passed local
playback and rotation in the published x64 saver. See [setup, ownership and proof boundaries](docs/ocuvera-integration.md).

## Status

The repository now runs 30 original modules in a live WPF window.
The owner-approved [Milestone 1](docs/milestones/milestone-1.md) selects 26
screensavers for v1 and subsequent Ocuvera Toasters integration. Twenty-five of
those selections have supported profiles. [Aquatic Realm](docs/ocuvera-integration.md#aquatic-realm)
uses the original `AQUA.AD`, `AD_RSRC.DLL` and `WIN87EM.DLL` in the same guest.
[Clocks](docs/research/clocks.md) runs the original AD20 `CLOCKS.AD` with
the same two DLLs and shows the local time. [Globe](docs/research/globe.md)
uses the same helpers and reads `AFTERDRK/BITMAPS/EARTH.BMP` from the
[external collection](docs/ocuvera-integration.md#globe). The original
`GLOBE.AD` projects and rotates the map.
[Marbles](docs/research/marbles.md) uses the same DLLs to run `MARBLES.AD`.
The guest draws the pins and stacks the colored marbles.
[Vertigo](docs/research/vertigo.md) runs from `VERTIGO.AD` alone. The guest
cycles 235 palette entries to recolor shapes it has already painted.
[Mountains](docs/research/mountains.md)
generates successive Earth landscapes and draws its own progress message
through a small host bitmap font. [Penrose](docs/research/penrose-regions.md)
uses original tile geometry, polygon regions and an eight-million-instruction
budget per guest call. The other modules retain their individual budgets.
[Wrap Around, Rose, Down the Drain, Starry Night and Warp](docs/research/five-originals.md)
run through the same original-code runtime. Include the original `ADW30.EXE` in
your collection for Starry Night. Its embedded dispatcher runs inside the guest.
Warp is an extra outside Milestone 1. Only Flying Toasters Pro remains, parked for now.
[Can of Worms, GeoBounce, Nocturnes and Punch Out](docs/research/bitmap-module-family.md)
extend the shared layer with polygon filling, bitmap resources and copied clipping
regions. Worms and Punch Out receive white starting images; all four run silently.
**[Tutorial 11](docs/ne-bitmap-resources.md)** follows a resource name through the
NE alias table and DIB decoder into typed RGB pixels and a PNG, using the same
implementation as the runtime's `LoadBitmap` handler.
[Gravity](docs/research/gravity-execution.md) adds separately owned off-screen
bitmaps, temporary memory DCs and masked blits for its original colored ball
trails. Its four-ball profile runs silently through an explicit unavailable-audio
implementation, including sound calls which still occur with Sound disabled.
[Stained Glass](docs/research/stained-glass-execution.md) adds per-DC coordinate
origins and raster mixing, rectangle helpers, pixels, explicit brush frames and
overlap-safe image copying. Its original code constructs repeated colored patterns
with fixed Complexity/Duplication/Color controls of 10/100/100. Three-pixel pen
strokes use a tested software approximation; historical pixel fidelity is not claimed.
[Shapes](docs/research/shapes-execution.md) adds owned solid brushes, null pens
and rectangles. Original code draws randomly colored ellipses and rectangles;
the host renders PALETTERGB components directly on its RGB surface, an explicit
adaptation rather than historical palette matching.
[Hard Rain](docs/research/hard-rain-execution.md) adds selected brushes and
solid ellipse drawing with one- and two-pixel outlines. Its five original drops
grow, thin, erase and regenerate. Software ellipse edges have a documented
one-pixel comparison bound for the tested ring sizes, not exact GDI raster fidelity.
[String Theory](docs/research/string-theory-execution.md) reuses the local heap
for three groups of 100 strings. [Zot!](docs/research/zot-execution.md) uses fixed
local allocations and draws/erases its lightning inside one DRAWFRAME call;
explicit presentation checkpoints make those transient images visible.
Both use fixed, tested controls. This completes the four-module heap group
from the readiness sweep.
Magic reuses the shared heap and pen/line services for a 100-line trail with
horizontal mirroring; it adds no new Windows APIs. See its
[execution evidence and fixed settings](docs/research/magic-execution.md).
Lasers adds a shared Win16 local heap for its original ray history. Start with
the [heap ownership and handle walkthrough](docs/win16-local-heap.md), or run
**Tutorial 10 - local heap and guest writes** for a self-contained F5 example.
See [Lasers' execution evidence](docs/research/lasers-execution.md) for its fixed settings and limits.
Fade Away runs its Radar effect over a white starting image and remains black when
the original fade finishes (see [execution notes](docs/research/fade-away-execution.md)).
Rainstorm uses fixed controls and now presents its intermediate lightning flash
with an explicit 80-ms host hold
(see [execution evidence and limits](docs/research/rainstorm-execution.md)). Its C# tutorials run real-mode
addition and near calls, a 16-bit protected-mode `CALL FAR`/`RETF` round trip,
and a synthetic C# host gateway with stop, dispatch, and guest resume in Unicorn.
Tutorial 05 reads Windows NE files into typed C# metadata and reports their
entry points, imports, resources, and an assumed After Dark invocation plan.
[Tutorial 06](docs/tutorial-06-load-library.md) now loads the source-built
Hello42 Win16 DLL, executes its startup through two limited host responses,
calls its export, and observes the guest store 42. This is a narrow loader
experiment; later lessons extend its mechanisms to a narrow original-module runtime.
[Tutorial 07](docs/tutorial-07-relocations.md) adds an interactive relocation
walkthrough: internal targets, entry ordinals, selector/offset/far-pointer
patches, and source chains. It prepares a local module without executing it.
[Tutorial 08](docs/tutorial-08-mondrian-initialize.md) executes original Mondrian
DLL startup, PREINITIALIZE, and INITIALIZE with checked guest records/handles,
five narrow Win16 services, and deterministic DOS date/time responses. It verifies
the guest's initialized state and stops before drawing.
[Tutorial 09](docs/tutorial-09-mondrian-frames.md) continues in the same guest,
executes Mondrian's BLANK/DRAWFRAME code, and saves 30 changed PNG images with
a local playback viewer and reproducibility report. The host supplies four
rectangle/brush APIs and a deterministic software surface.

Prior research has established the After Dark lifecycle, inspected several
real modules, and established executable profiles for Spiral Gyra and Stained Glass.
A narrow protected-mode
far-call probe and a two-call host-gateway probe now pass; segment protection
and broader Win16 behavior still require conformance experiments.

See:

- [Where to look in the runtime: stack, registers, mocked calls, and drawing](docs/runtime-code-map.md)
- [Where the heap bytes live, what handles mean, and what Free does](docs/win16-local-heap.md)
- [Architecture](docs/architecture.md)
- [Current status and proof boundary](docs/current-status.md)
- [Local module import/API census](docs/research/ad-import-census.md)
- [Readiness audit of the expanded 65-module collection](docs/research/windows98-readiness-audit.md)
- [Next modules after the heap group: current reassessment](docs/research/module-readiness-after-heap.md)
- [Original whole-folder compatibility sweep](docs/research/module-readiness-sweep.md)
- [Mondrian's constrained visuals path](docs/research/mondrian-static-analysis.md)
- [Local MS-DOS source reference](docs/research/dos-source-reference.md)
- [Agent collaboration charter](AGENTS.md)
- [Run and understand the tutorials](docs/tutorials.md)
- [Run the automated tests](docs/testing.md)
- [Reproduce the pinned Watcom Win16 toolchain](docs/watcom-toolchain.md)

For lessons, open `AfterDarker.sln` in Visual Studio with .NET 10 support,
select **AfterDarker.Tutorials** as the startup project, and press **F5**.
The single console project runs tutorial 01 by default and exits after printing
`AX = 12 (0x000C)`. The first build restores its dependencies automatically.
See the tutorial guide for prerequisites and the Windows compatibility setting.
Select the `Tutorial 02 - stack and near call` launch profile to run the stack
experiment instead.
Select `Tutorial 03 - protected-mode far call` for the guest-to-guest far call.
Select `Tutorial 04 - host gateway` for a far call serviced by C#.
Select `Tutorial 05 - NE file inspection` to inspect a local `.AD` file. It
prompts for a path, reports metadata, and exits without executing guest code.
To supply the path from the command line:

```powershell
dotnet run --project src/AfterDarker.Tutorials --no-launch-profile -- 05 "C:\repos\after-darker\ad\Mondrian.ad"
```

For the compiler-built DLL execution lesson, run
`./tools/build-win16-fixture.ps1` once, then select **Tutorial 06 - load Win16
library** for F5, or **Tutorial 06 - instruction trace** to see fetched bytes
and registers. The [detailed walkthrough](docs/tutorial-06-load-library.md)
explains each memory assignment, register input, loader patch, and return frame.

Select **Tutorial 07 - relocation walkthrough** for a built-in example that
pauses after every patch, or **Tutorial 07 - local NE relocations** to supply
your own module path. The built-in example needs neither Watcom nor private
files. See [the relocation guide](docs/tutorial-07-relocations.md).

Select **Tutorial 08 - initialize local Mondrian** to supply your module path
and run original initialization, or **Tutorial 08 - initialization trace** to
see instructions. The [initialization guide](docs/tutorial-08-mondrian-initialize.md)
explains records, handles, registers, interrupt resume, and the exact supported
artifact. No Watcom build is needed for this lesson.

Select **Tutorial 09 - capture Mondrian PNG frames** to run the first original
animation capture. Output stays under ignored `artifacts/mondrian-frames/`.
Open the generated `index.html` to play or step the images.

```powershell
dotnet run --project src/AfterDarker.Tutorials --no-launch-profile -- 09 ad/Mondrian.ad
```

To read just the Windows service implementations, open
[Win16Api.cs](src/AfterDarker.Core/Win16/Win16Api.cs). Tutorials 06 and 08 share
these named C# methods, also used by tutorial 09. Import binding and register/stack handling live elsewhere;
each guest has its own service state. See [the implementation guide](docs/win16-implementations.md).

Run `dotnet test` from the repository root for the C# test suite. The solution
contains the engine-independent `AfterDarker.Core` library, the reusable
`AfterDarker.Runtime` session library, the educational console app, and
`AfterDarker.Tests`. See [explicit session lifetime](docs/mondrian-session.md). Keep `AfterDarker.Tutorials` as the startup project for
F5; automated tests are available separately through Test Explorer.

## Guiding principles

- Execute original module code where practical; clearly label native
  recreations and modern adaptations.
- Build only the Win16 surface demonstrated by real module evidence.
- Prefer deterministic, observable components over opaque compatibility magic.
- Keep the CPU engine, NE loader, Win16 personality, After Dark host, and
  renderer replaceable at explicit boundaries.
- Make the project educational. Every supported import and loader behavior
  should be explainable.
- Treat original modules as bring-your-own local inputs. Do not commit or
  redistribute them through this repository.

Local After Dark copies and supporting files for testing belong in the root
`ad/` directory, which Git ignores in its entirety. These are private,
bring-your-own inputs; do not force-add or redistribute them. Public tests must
use self-contained fixtures or artifacts generated from source.

To recover additional modules from a Windows 98 VM, follow
[Copying files out of VirtualBox with 7-Zip](docs/virtualbox-file-transfer.md).
The guide includes the observed local setup, shutdown and extraction steps,
read-only discovery commands, and how to preserve helper DLLs and separate releases.

## Two possible execution strategies

The architecture deliberately leaves room for two experiments:

1. Use WineVDM/OTVDM as a sidecar with a small Win16 After Dark runner and move
   frames into the modern application.
2. Embed a software x86 engine and implement a purpose-built NE loader plus the
   narrow Win16/After Dark compatibility surface in-process.

WineVDM is strong evidence that the overall approach is viable. A custom engine
would provide tighter control, better diagnostics, and a cleaner rendering
boundary, but it must first pass segmented protected-mode conformance probes.

## Legal and project status

After Darker is an independent preservation and interoperability experiment. It
is not affiliated with the original After Dark publishers or module authors.
No project license has been selected yet. Dependency and distribution licenses
must be reviewed before code or third-party components are shipped.

## Puzzle and the rendering decision

Puzzle is the seventeenth supported artifact. Select **Puzzle - hand rolled** in
the WPF launch profiles, load your own supported module, or run console lesson 12.
See [Puzzle's mechanism and limits](docs/research/puzzle-execution.md).

The native Windows GDI playback spike has been removed. Its controlled comparison,
code examples and reasons for choosing the hand rolled path are preserved in
[the decision record](docs/research/native-gdi-spike-decision.md).
