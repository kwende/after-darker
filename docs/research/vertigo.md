# Vertigo and animated palette indices

## Original execution

The [AD20 profile](../../src/AfterDarker.Runtime/Modules/VertigoProfile.cs)
accepts `VERTIGO.AD` with SHA-256
`E15A2A1F36B5411EE8D42668E478E45D53C7EE61B1668936EAEEB8A122928735`.
The module imports WIN87EM. The original x87 instructions run with the
existing fixup policy and the tested path never calls the emulator import.
This revision ran without a companion DLL or external bitmap.

The original [post-Aquatic probe](after-aquatic.md) stopped at
RealizePalette. With Globe's changes it returned zero at S2:0744.
The next operation we lacked was an indexed CreateSolidBrush, returning
to S2:083E. The guest pushed 0100h then 0000h, a COLORREF of 01000000h.
That specifies entry zero of the selected palette. Treating its low bytes
as an RGB value would turn it black.

## Why the old pixels move

The guest fills a LOGPALETTE with 235 reserved entries and creates an
independent GDI object. When drawing a shape it selects that palette,
realizes it, uses indexed objects, restores the old objects and restores
the stock palette. It can then change the colors of **existing** pixels.

```text
Shape draw       PALETTEINDEX(i) + DC palette h -> RGB and a retained (h,i)
Palette change   rotate 235 entries in DGROUP -> AnimatePalette(h,0,235,...)
Display update   change the RGB of pixels still owned by the affected entries
```

At S2:0D7B the original saves entry zero and shifts the remaining entries
down one slot. It writes the saved entry at the end and calls GDI #367
at S2:0DEE. No host-side rotation algorithm is involved. A test checks that
this call alone changes a previously painted image, with no other GDI call
on that draw.

[PixelSurface.Palette](../../src/AfterDarker.Core/Rendering/PixelSurface.Palette.cs)
adds a lazy four-byte-per-pixel array only when drawing reserved indices
on a display in copy mode. An RGB overwrite removes the reference even
if the visible bytes stay identical. Deleting a palette freezes the last
colors and drops its references before handle reuse. Selecting a different
palette and deleting a brush leave the references intact. Ordinary RGB
pixels, memory bitmaps and mixed raster results retain no palette link.

Open Watcom `h/win/win16.h` lines 1134, 2223 and 2285 supply the COLORREF
macro and Win16 signatures. AnimatePalette is **void** with 10 bytes of
Pascal arguments. Pie returns BOOL in AX and pops 18 bytes. The modern
[AnimatePalette documentation](https://learn.microsoft.com/en-us/windows/win32/api/wingdi/nf-wingdi-animatepalette)
informs the PC_RESERVED rule only. We keep the destination flags, update
its RGB entries and refresh the affected display pixels. The host still
reports a true-color display and zero physical palette changes.

## Geometry and controls

The fixed host settings are `2/90/100/20`. The first selects the original
Stingray palette routine at S2:1031. The other three set spiral pitch,
color speed and delay. At S2:06BC and S2:09C9 the module uses 100 minus
color speed as the threshold for advancing an index. With the earlier
probe's 50, the first 18 circles all used index zero. At 100 successive
rings visibly differ. The delay leads to a 2,500 ms guest tick threshold.
These are host choices. The module itself chooses shapes and positions.

The guest calls GDI Pie at S2:0BFA after skipping identical radial points.
[Our rasterizer](../../src/AfterDarker.Core/Rendering/PixelSurface.Pie.cs)
uses the existing ellipse rows and the [counterclockwise radial order](https://learn.microsoft.com/en-us/windows/win32/api/wingdi/nf-wingdi-pie).
It intersects two half-planes for a small sweep and takes their union for
a sweep over half a turn. The pen and brush must have the same color, the
pen must be one pixel wide and the mix must be copy. The radial edges and
three-pixel Rectangle stroke are software approximations. No Windows 3.1
pixel or timing comparison has been made.

## The last 948 bytes

The full-screen CLOSE branch at S2:0348 calls the same function as BLANK.
With this palette choice it unlocks and frees the old local buffer,
allocates 03B4h bytes with LMEM_ZEROINIT at S2:1066, then locks that fixed
block. It deletes the previous palette, creates another and deletes that
GDI object at S2:0357. The final **local** buffer survives WEP. Repeated
palette creation reused the same single block in the long run.

[Unload](../../src/AfterDarker.Runtime/AfterDarkSession.Libraries.cs)
can retire one fixed, unlocked local allocation after successful WEP.
The default profile recognizes none. Vertigo requires the observed size,
matching handle at DGROUP:0024, far pointer at 0872 and a 0300h header
with 235 entries. The allocator records this separately as
`LocalHeapSnapshot.ReleasedAtUnload`. Unrecognized allocations still fail
shutdown. No guest LocalFree is synthesized.

## Verification

The 640×480 diagnostic run executed 24,000 draws with a stepping clock.
It recorded 1,682 Ellipse, 13,155 Pie, 886 Rectangle and 7,790 AnimatePalette
calls and clean shutdown. Draw 10,874 first reached the three-pixel
Rectangle branch. The counts describe guest calls, independent of monitor
refresh. The [public tests](../../tests/AfterDarker.Tests/Conformance/VertigoGatewayTests.cs)
use synthetic guest programs. The [private suite](../../tests/AfterDarker.Tests/LocalLibraries/VertigoTests.cs)
uses the original at three guest sizes. See [Ocuvera](../ocuvera-integration.md#vertigo)
for the separate presentation checks.

```powershell
$env:AFTER_DARKER_WIN98 = (Resolve-Path ad/windows98-2026-09-20).Path
dotnet test --project tests/AfterDarker.Tests -c Release -p:TestLocalLibraries=true --filter "FullyQualifiedName~VertigoTests"
```
