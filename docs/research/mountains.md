# Mountains on the shared Win16 runtime

December 23, 2026. The original module chooses and shades the triangles,
writes its progress message and decides when to generate another landscape.
The host keeps the previous image visible between changes.

## Artifact and profile

The AD20 `MOUNTAIN.AD` and `Mountains.ad` copies have SHA-256
`601D1799169530D319A625B40A18DFA7633B00E27518BB0B3DDDE02E1C44DC86`.
This NE image has seven segments, an 8 KiB local heap and 640 OS fixup sites
handled by the existing validated x87 path. The production profile uses
strict import binding. Unused AnimatePalette and PostQuitMessage imports
have symbolic traps. No palette animation or message loop is emulated.

The [profile](../../src/AfterDarker.Runtime/Modules/MountainsProfile.cs)
checks the globals written by the guest. The following addresses are offsets
within the first code segment and DGROUP respectively.

| S1 instruction | DGROUP | Meaning |
| --- | --- | --- |
| 0017 | 0CBA | Startup stores its instance |
| 004F | 0A64 | MODULE at 003E saves the HDC |
| 005E, 0061 | 0C56 | First GlobalLock returns the system pointer |
| 007D, 0080 | 0D5A | Second GlobalLock returns the module pointer |
| 00AF or 00BD | 0222 | Rejected or accepted host compatibility fields |

The host selects **Mountains, Earth, complexity 3, zoom 50** using control
words 2/2/3/50, a full drawing area, square pixels, 96 DPI and RGB24.
The original controls include random views and planets. This fixed choice
keeps the guest on a tested color path. In the [earlier trials](after-penrose.md)
complexity 3 started terrain sooner and regenerated within 900 draws.
Complexity 4 held its first image through the end of the 1,800-draw trial.
The two WPF hosts use 640×480. The profile accepts 128–800 by 128–600.
Small surfaces can clip the single status line.

## Three gateway calls

Signatures follow the pinned Open Watcom 2026-09-01 `h/win/win16.h`
declarations and the repository's [ordinal table](../../src/AfterDarker.Tutorials/Inspection/Win16OrdinalNames.tsv).
All three are FAR PASCAL with a word in AX. The
[gateway tests](../../tests/AfterDarker.Tests/Conformance/MountainsGatewayTests.cs)
exercise argument decoding, returns and stack restoration.

| Import | Argument bytes | Host behavior |
| --- | ---: | --- |
| USER #249 GetAsyncKeyState | 2 | The guest polls virtual key 1. All guest input is up with no press history. Real input remains with the host. |
| GDI #33 TextOut | 12 | HDC, signed x/y, far byte pointer, signed count. The guest supplies the text and position. |
| GDI #6 SetPolyFillMode | 4 | Store ALTERNATE (1) or WINDING (2) per DC and return the old value. Invalid mode returns zero without mutation. |

TextOut validates up to 256 bytes before drawing and never searches for a
terminator. The [hand-drawn font](../../src/AfterDarker.Core/Rendering/StatusFont.cs)
covers Latin A–Z, a–z, space, comma, period and colon. Other characters fail before
any partial output. Cells are 7×14 with doubled source rows. This is a host
adaptation of the lettering. The [software raster](../../src/AfterDarker.Core/Rendering/PixelSurface.Text.cs)
uses DC colors, background mode, origin and clip. Mountains uses the
[default alignment](../win16-implementations.md#text-layout), left/top
with no current position update. No native font or hardcoded message
is required.

A rectangle traced twice in the same direction distinguishes the two fill
rules. The interior has depth two. ALTERNATE tests whether depth is odd,
so it leaves the interior empty. WINDING tests for nonzero depth and fills
it. [PolygonScanlines](../../src/AfterDarker.Core/Rendering/PolygonScanlines.cs)
already computed that depth for Penrose. Polygon now takes its rule from
the DC. CreatePolygonRgn keeps its explicit argument.

The short probe counted twice as many SetPolyFillMode calls as Polygon
calls. The longer run disproved that ratio. S2:2755 selects WINDING before
conditional geometry decisions. The subsequent Polygon calls at S2:2957,
2CD4 and 2CEF need not execute every time. A fill-mode call alone supplies
no evidence that a polygon reached the screen.

## What ran

The [local suite](../../tests/AfterDarker.Tests/LocalMountains/MountainsTests.cs)
opens the registered bytes. Each deterministic session ran 3,600 draws with
a clock advancing 16 ms per query. Both 640×480 and 800×600 gave 495 RGB
changes, 3,600 input polls, 2,724 fill selections and 1,348 polygons.
Draw 3 showed the original geological progress line at (20,40). The peak
was 58,602 instructions on draw 1,190 within a 200,000 per-call budget.
The inherited 4,096 service-exit limit and native time limits remain.

The test samples an image after 60 unchanged draws, requires more than
eight colors and compares all RGB bytes with the preceding sample. This
excludes the initial text, blank frames and repeated copies of a still.

| Last changing draw | 168 | 744 | 1,319 | 1,883 | 2,472 | 3,048 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Distinct colors at 640×480 | 15 | 43 | 41 | 21 | 50 | 27 |

Two three-minute live runs each yielded 13 different settled images
using a one-second quiet interval. First landscapes settled at 2.53 and
1.27 seconds. Subsequent ones came about 14 seconds apart. Awaited stops
took 17.7 and 7.8 ms. Both returned CLOSE=0 and WEP=1 with no owned
drawing objects, heap blocks or outstanding locks. Sparse mailbox updates
during the holds are expected. The guest continues polling and drawing
calls still return.

Visual review of the status line, multiple deterministic images and WPF
readback showed changing faceted green slopes, blue water and light peaks.
The standalone player presented 30 images, checked the WPF bitmap against
the worker copy, restarted and closed while playing. The separate
[published Ocuvera test](../ocuvera-integration.md) exercised the real
scene adapter and simulated overnight selection. These tests establish
original-code playback. Pixel, font and timing equivalence with Windows 98
remain unmeasured. See [test instructions](../testing.md#optional-mountains-tests).
