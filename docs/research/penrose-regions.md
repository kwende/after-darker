# Penrose from polygon regions to production playback

December 23, 2026. The [production profile](../../src/AfterDarker.Runtime/Modules/PenroseProfile.cs)
runs the original AD20 guest in both hosts. The early diagnostic below
explains why a working allocator still left the screen black and why a
later layout could exhaust a budget that sufficed for hundreds of draws.

## Evidence and scope

The original AD20 PENROSE.AD has SHA-256
`42C32067DA430B3D4C68B99F196267173AE9E7571A4D8400CF06A2673799093A`.
[Run the opt-in tests](../testing.md#fixed-global-heap-and-optional-penrose-tests)
with the default deterministic clock, retained verified x87 sites, square
pixels, 96 DPI, RGB24 and BLANK=11. Production uses the regular import registry.
The session starts with a black surface. All positions and raster calls
come from the original code.

At S2:1B53 the guest computes the address of a local array at SS:[BP-16h].
The first GDI #63 call in the 320×240 Random run passed 0040:0F92, five
POINTs and fill mode 1. The points were (-3,-383), (-93,-260), (52,-213),
(-3,-289), (-3,-383). Each POINT contains two signed words. The first
and last points coincide. The far call returns at S2:1B65.

## A region is reusable coverage

Creating a region paints nothing. The caller can reuse its stack as soon
as GDI returns. [PolygonScanlines](../../src/AfterDarker.Core/Rendering/PolygonScanlines.cs)
intersects the closed path with each integer row. Count an edge at its
upper endpoint and exclude its lower endpoint. A horizontal edge contributes
nothing. Round each crossing up to an integer using a signed 64-bit product
and group coincident crossings. ALTERNATE keeps odd depth. WINDING keeps
nonzero signed depth. These rules give half-open runs of covered pixels.

[RegionBands](../../src/AfterDarker.Core/Rendering/RegionBands.cs) extends a
band only when every interval in the next row matches. The resulting list
supports binary search for clipping. Its extents describe covered pixels,
which can differ from the vertex extrema. For Penrose's first polygon modern
GDI returned 139 rectangles and 8,402 pixels with bounds [-93,-381,52,-213).
A public test checks the complete coverage after translating the drawing
origin to bring the offscreen polygon into view. The ordinary Polygon path
shares the crossing calculation and retains its separate outline and ROP2.

RGN_DIFF and RGN_AND split at either input's vertical boundaries. Each
horizontal pass keeps gaps or overlaps, respectively. Both input geometries
are read before replacing the result, so either source handle may also be
the destination. A previously selected clip stays intact.

## Why the first successful run stayed black

A control run with a zero drawing-region handle returned from 250 draws
and freed all 870 allocations. It had no visible changes. At S2:1BA4 the guest
reads the far pointer at DS:127A, pushes the first WORD of that record,
then passes its local bounding RECT to RectInRegionOld. That word is
[AD_MODULE.hDrawRgn](after-dark-sdk.md) in the recovered SDK. A zero handle
made every visibility query fail.

An opt-in session now registers a full-display rectangle as a host-owned
region and writes its handle to AD_MODULE before startup. It permits queries,
copying and use as a source. Guest deletion and replacement cannot mutate it.
The 256 guest-owned region slots and leak checks remain independent.

With that one host field supplied, the first six polygons missed the screen.
Draw 17 accepted a polygon, made a second one, subtracted the two and
reused an input handle. Further observed steps included intersecting a
region with the host drawing area, selecting the copied clip, painting
elliptical frames inside it and stroking a line sequence. The first
completed image change covered 5,352 pixels, of which 5,313 were chromatic.

## Win16 calls and bounds

The local pinned Watcom win16.h declarations, the [ordinal census](ad-imports.csv)
and the [Wine Win16 export table](https://github.com/wine-mirror/wine/blob/master/dlls/gdi.exe16/gdi.exe16.spec)
identify the interfaces. All new entries use Pascal cleanup and AX returns.
The guest far-pointer buffers are checked before use.

| GDI | Arguments in source order | Stack bytes | Return |
| --- | --- | ---: | --- |
| 63 CreatePolygonRgn | POINT far*, signed count, signed mode | 8 | region handle or zero |
| 134 GetRgnBox | region, RECT far* | 6 | complexity or zero |
| 99 LPtoDP | HDC, POINT far*, signed count | 8 | BOOL |
| 101 OffsetRgn | region, signed dx, signed dy | 6 | complexity or zero |
| 181 RectInRegionOld | region, RECT far* | 6 | BOOL |
| 41 FrameRgn | HDC, region, brush, signed width, signed height | 10 | BOOL |
| 37 Polyline | HDC, POINT far*, signed count | 8 | BOOL |

The shared limits are 256 points, 65,536 retained rectangles per region,
and 1,048,576 edge/row or band-interval visits per construction or combination.
LPtoDP uses the current MM_TEXT window origin. Translations that exceed
signed-word coordinates fail without partially updating the result.

FrameRgn paints the inside border. Subtracting the interior that completely
contains a width/height neighborhood preserves concave corners. A summed-area
table bounds the work and includes offscreen neighbors. Only writes see the
DC clip. The thickness limit is 256 per axis. Elliptic fill and framing reuse
the existing pixel-center approximation. Elliptic combination and general
elliptic intersection queries remain outside the implemented paths.
Polyline preserves the current position, uses COPYPEN with widths 1–3 or a
null pen and never closes a path implicitly. The two wider strokes use
round-ended geometric approximations.

[Native comparisons](../../tests/AfterDarker.Tests/Conformance/PolygonRegionRasterTests.cs)
cover the initial offscreen polygon, 256 deterministic pairs across both fill
rules and both combination modes, inside frames of a clipped concave polygon
and open polylines. One-pixel line samples match exactly. Wider pen samples
use a one-pixel neighborhood bound. Native Windows GDI is a test oracle only.
These comparisons do not establish Windows 98 visual or timing fidelity.

## Execution measurements

The five individual tile settings (Vanilla, Bubbles, Crop Circles, Rhombus
Room and Arc De Triomphe) each changed 16 of 100 draws at 320×240, showing
distinct color images. All five closed successfully. The first diagnostic
used Random with a budget of two million guest instruction visits per call.

| Size | First visible draw | Standard tested close | First draw over budget in a longer run |
| --- | ---: | ---: | --- |
| 320×240 | 17 | 1,200 | None through 1,200 |
| 640×480 | 15 | 120 | 125 |
| 800×600 | 16 | 150 | 155 |

To isolate the limit, an ignored test build allowed four million instructions
per call for the two larger sizes. The timing, service-exit and memory limits
were retained. All three runs below returned
from CLOSE and WEP with no outstanding guest regions, blocks or locks.

| Size | Draws | Changed | Polygon creations | Allocated and freed | Peak live blocks | Most instructions in one draw |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 320×240 | 1,200 | 498 | 1,453 | 2,477 | 183 | 1,066,870 |
| 640×480 | 1,200 | 751 | 1,929 | 2,000 | 442 | 2,520,688 |
| 800×600 | 1,200 | 752 | 2,263 | 1,664 | 634 | 3,843,731 |

At 640×480 draws 125 and 400 took 2,050,565 and 2,520,688 instructions.
At 800×600 draws 155 and 520 took 2,731,042 and 3,843,731. These four calls
made no GDI requests and left pixels unchanged. Draw 520 allocated 571
blocks, called PtInRect 571 times and freed 157 blocks. Live allocations
went from 219 to 633. This is consistent with preparing more geometry.
The contents of each record and the exact generation algorithm remain open.

## What consumed the instruction budget?

[SegmentedGuest.RunUntil](../../src/AfterDarker.Runtime/SegmentedGuest.cs)
sets the phase counter to zero when a host invocation starts. The code
hook increments it before execution. Its unit is a guest instruction visit,
including synthetic caller and gateway stops. Loops count each pass. KERNEL,
USER and GDI services run in managed code outside the guest. Returning from
a service resumes the same phase with the count intact. The separate
lifetime counter gives per-call deltas without retaining a complete trace.

For a control measurement, an ignored diagnostic build added a CS:IP
histogram only on DRAWFRAME 520 of the 800×600 run. The 3,843,731 samples
matched the uninstrumented draw's counter delta. The two tight loops below
are in the original S2 segment, with SS-independent lookup in DS:0884.

| Instruction range, inclusive | Purpose | Entries checked | Instruction visits |
| --- | --- | ---: | ---: |
| 0010:0014–0021 | Find a zero handle in the module's table | 208,437 | 1,041,614 |
| 0010:00E2–00F1 | Find the supplied selector for release | 55,192 | 330,995 |

At 001C the guest compares the word at 0884h plus twice the index with
zero. At 00ED it compares that same indexed word with the saved selector.
Each loop starts at index zero. The increment is skipped on each initial
probe. The difference between comparisons and increments was 571 and 157,
matching the observed allocation and free counts. Together these two
linear searches account for 1,372,609 visits (35.7%). Changing the host's
free list cannot eliminate that guest work. No guest code was patched.

## Production budget and rotation

Each profile now supplies its own instruction limit. Penrose uses eight
million, Random (5/0/0/0), and a guest surface from 128×128 through 800×600.
Both WPF hosts use 640×480. The extra allowance covers the module's own
table scans. It does not alter guest code, clocks or presentation speed.
Each invocation still has independent checks for 4,096 service exits,
three seconds per native slice and five seconds of accumulated native time.
The code hook checks the PC on each guest instruction. It only snapshots all
registers for tracing or an explicit INT. Two-byte instructions are inspected
to identify INT imm8.

Two runs of the [deterministic tests](../../tests/AfterDarker.Tests/LocalPenrose/PenroseSoakTests.cs)
produced the same counts. Every allocation was freed on shutdown. Draw times
include host work and varied with machine load.

| Guest | Draws | Changes | Draws above 2M | Peak visits (draw) | Allocations | Peak blocks | Slowest draw across runs |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 640×480 | 12,000 | 7,328 | 18 | 2,774,263 (6,072) | 15,255 | 450 | 2.36 s |
| 800×600 | 6,000 | 4,008 | 8 | 4,158,900 (3,651) | 6,743 | 637 | 4.19 s |

The second row explains why the four-million experiment was insufficient.
These peaks describe the exercised sequence. Future layouts can still hit
an independent guard.

The live 640×480 worker ran seven minutes, the longest configured Ocuvera
turn. First change arrived after 4.62 s. The last observed change was
8,620 at draw 13,644. The consumer received 7,896 changed images through
the latest-frame mailbox. Stop took 85 ms and all 17,172 blocks were freed.

To isolate cancellation during expensive geometry, the paced worker ran
with a deterministic guest clock. An import observer requested stop after
allocation 750 inside draw 125. The guest continued through allocation 948,
returned from DRAWFRAME and then ran CLOSE and WEP. Cleanup completed
1.15–1.21 seconds after the request in two runs. This preserves a valid
guest stack at the cost of waiting for the current call. It gives no
worst-case stop guarantee.

See [Ocuvera acceptance](../ocuvera-integration.md) for the separate packaged
host check. Traces, original images and local reports stay under the ignored
`artifacts/penrose-gdi/` and `artifacts/penrose-playback/` directories.
