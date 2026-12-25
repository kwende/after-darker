# Reading the Win16 implementations

Start with [Win16Api.cs](../src/AfterDarker.Core/Win16/Win16Api.cs). This is the
class to build on as our Windows support grows. Both the Hello42 and original
Mondrian lessons call its methods.

```csharp
uint GetVersion();
ushort Wsprintf(FarPointer16 destination, FarPointer16 format, Func<ushort> readWord);
ushort GetModuleFileName(ushort instance, FarPointer16 destination, short capacity);
ushort GetPrivateProfileString(FarPointer16 section, FarPointer16 key, FarPointer16 defaultValue,
    FarPointer16 destination, short capacity, FarPointer16 fileName);
bool LocalInit(ushort dataSelector, ushort start, ushort bytes);
ushort LockSegment(ushort dataSelector, ushort segment);
bool UnlockSegment(ushort dataSelector, ushort segment);
ushort LocalAlloc(ushort dataSelector, LocalMemoryFlags flags, ushort bytes);
FarPointer16 LocalLock(ushort dataSelector, ushort handle);
ushort LocalUnlock(ushort dataSelector, ushort handle);
ushort LocalFree(ushort dataSelector, ushort handle);
ushort GlobalAlloc(GlobalMemoryFlags flags, uint bytes, ushort callerCodeSelector = 0);
ushort GlobalFree(ushort handle);
uint GlobalHandle(ushort selector);
FarPointer16 GlobalWire(ushort handle);
bool GlobalUnWire(ushort handle);
FarPointer16 GlobalLock(ushort handle);
ushort GlobalUnlock(ushort handle);
ushort CreatePalette(FarPointer16 logicalPalette);
ushort SelectPalette(ushort hdc, ushort palette, bool forceBackground);
void AnimatePalette(ushort palette, ushort first, ushort count, FarPointer16 source);
bool Pie(ushort hdc, Rectangle16 bounds, Point16 start, Point16 end);
ushort GetDC(ushort hwnd);
bool ReleaseDC(ushort hwnd, ushort hdc);
short GetDeviceCaps(ushort hdc, short index);
ushort SetTextAlign(ushort hdc, ushort flags);
uint GetTextExtent(ushort hdc, FarPointer16 text, short count);
ushort CreateBitmap(short width, short height, byte planes, byte bitsPerPixel, FarPointer16 bits);
uint GetBitmapBits(ushort handle, int count, FarPointer16 destination);
uint SetBitmapBits(ushort handle, uint count, FarPointer16 source);
ushort CreateCompatibleBitmap(ushort sourceHdc, ushort width, ushort height);
ushort SetStretchBltMode(ushort hdc, short mode);
ushort StretchDIBits(ushort hdc, short destinationX, short destinationY, short width, short height,
    short sourceX, short sourceY, short sourceWidth, short sourceHeight,
    FarPointer16 bits, FarPointer16 info, ushort usage, uint operation);
FarPointer16 GetDOSEnvironment();
uint GetTickCount();
void SetRect(FarPointer16 destination, short left, short top, short right, short bottom);
bool PtInRect(FarPointer16 rectangleAddress, Point16 point);
ushort GetStockObject(short index);
short FillRect(ushort hdc, FarPointer16 rectangle, ushort brush);
void InvertRect(ushort hdc, FarPointer16 rectangle);
bool Ellipse(ushort hdc, short left, short top, short right, short bottom);
```

Read these as ordinary C# functions. Arguments have been read from the
guest stack, which still contains the active call frame. Return values have
not yet been placed into CPU registers.

| Method | What our current implementation does |
| --- | --- |
| GetVersion | Returns the version supplied by the host. |
| GetWinFlags | KERNEL #132 takes no arguments and returns the session's [Windows capability flags](research/ad-rsrc-investigation.md#windows-flags-and-the-next-load-request) in DX:AX. |
| LoadLibrary | KERNEL #95 accepts a checked far pointer to an ANSI name. Returns a started [dependency](research/ad-rsrc-investigation.md#original-win87em) or [GDI/USER instance](research/marbles.md#compatibility-model) in AX, 2 for an absent file, 3 for paths or 8 on system segment exhaustion. Pops four bytes. No host lookup. |
| FreeLibrary | KERNEL #96 consumes one instance WORD and releases an explicit reference. Void preserves AX and DX. The underlying image stays pinned. |
| GlobalSize | KERNEL #20 consumes one handle WORD and returns the entire block length in DX:AX, or zero for unknown or retired handles. |
| GetModuleFileName | KERNEL #49 takes an instance WORD, a writable far pointer and a signed capacity WORD. Returns the copied character count in AX and pops eight argument bytes. [AD_RSRC uses its own instance during startup](research/ad-rsrc-investigation.md#filename-and-palette-setup). |
| wsprintf | USER #420 takes two far pointers and variable words. [C calling convention](runtime-code-map.md#far-c-calls), character count in AX, caller cleanup. |
| GetPrivateProfileString | KERNEL #128 reads a [named guest setting](#private-profile-strings). Five far pointers and one signed size occupy 22 argument bytes. The result goes in AX. |
| LocalInit | Validates the selector and zero-filled reservation, then publishes the allocator with one lock on its enclosing data segment. Configured failure publishes neither. |
| LockSegment / UnlockSegment | Adjust the [automatic data segment lock count](#automatic-data-segment-locks) by explicit selector or caller DS. |
| LocalAlloc | Allocates a bounded slice of guest data memory and returns a fixed offset or movable identity. Zero-init clears reused payload bytes. |
| LocalLock | Resolves a local handle under caller DS and pins a movable block; AX is the near offset, DX its selector. |
| LocalUnlock | Decreases a movable lock count; zero after the last lock is normal. |
| LocalFree | Releases the identity and coalesces its free extent; it does not unmap memory or free an OS allocation. |
| GlobalAlloc / GlobalFree | Acquire and retire an owned fixed or movable global block. |
| GlobalHandle | Recover the live heap handle from its selector. |
| GlobalLock / GlobalUnlock | Count resident host borrows. Nondiscardable global allocations return a checked pointer without a counted borrow. |
| GlobalWire / GlobalUnWire | Count explicit holds on a guest allocation. The last successful unwire returns TRUE. |
| GetDOSEnvironment | Returns the address of a supplied empty guest environment; rejects absent or unsupported contents. |
| GetTickCount | Reads the per-guest clock: deterministic stepping for tests/captures or monotonic elapsed time for live playback. USER #15 GetCurrentTime uses this same method. |
| SetRect | Writes the four signed corners unchanged to checked guest memory. |
| GetStockObject | Returns stock white/black/null brushes (0/4/5), white/black/null pens (6/7/8) and DEFAULT_PALETTE (15). Stock objects do not consume created-object capacity. |
| IsRectEmpty | Reads a checked signed RECT; nonpositive width or height returns TRUE without mutation. |
| PtInRect | Reads a checked guest RECT and tests a signed by-value POINT; left/top inclusive, right/bottom exclusive. Empty/inverted rectangles return false. |
| FillRect / FrameRect | Use the explicit brush to fill or border a clipped rectangle, independently of the selected brush and ROP2. |
| InvertRect | Resolves the HDC; inverts the clipped rectangle's RGB bits. |
| CreatePen | Allocates a bounded, reusable guest identity retaining RGB or PALETTEINDEX and width 0–3. Width zero becomes one. |
| CreateSolidBrush | Allocates a bounded guest brush with direct RGB/PALETTERGB or an index resolved against the drawing DC. |
| SelectObject | Selects a supported pen/brush/bitmap into its own HDC slot and returns the previous object of that kind. A bitmap requires a memory DC and cannot be selected by two DCs. |
| CreatePalette | GDI #360 takes a far pointer to a [logical palette](#logical-palettes), returns HPALETTE in AX and removes four argument bytes. |
| SelectPalette | USER #282 takes HDC, HPALETTE and BOOL, removes six argument bytes and returns the previous [palette handle](#palette-selection) in AX or zero on failure. |
| GetDC / ReleaseDC | USER #66 takes a window handle and returns a [common screen DC](#common-screen-dcs). USER #68 takes the window and DC handles and returns 1 on release, 0 on failure. Both return in AX with two and four argument bytes respectively. |
| GetDeviceCaps | GDI #80 takes an HDC and signed index, returns a [display capability](#display-capabilities) in AX and removes four argument bytes. |
| DeleteObject | Releases an owned pen, brush, bitmap or palette only when no HDC selects it. Also deletes regions and memory DCs. Copied region geometry survives handle deletion. Stock objects stay host-owned. |
| MoveTo | Updates the HDC current point and returns its previous coordinates. |
| LineTo | Advances the current point. Thin strokes exclude the endpoint. Two- and three-pixel strokes use round-ended capsules. A null pen only moves the point. |
| Ellipse | Uses the selected solid brush and optional pen without changing the current point; software raster policy is documented in the Hard Rain/Shapes guides. |
| Rectangle | Uses the selected solid brush and null, one- or three-pixel pen, preserving the current point; native-tested bounds include NULL_PEN's additional right/bottom contraction. |
| CreateCompatibleDC / DeleteDC | Allocate/release a bounded memory DC with default attributes; deleting it releases selections but retains separately owned bitmap pixels. |
| GetBitmapBits, SetBitmapBits | GDI #74 and #106 transfer [device bitmap bytes](#bitmap-bits) between a guest buffer and an owned bitmap. |
| CreateBitmap | GDI #48 creates an [empty one-bit bitmap](#createbitmap) without a DC. Initial pixel data and other formats are guarded. |
| CreateCompatibleBitmap | GDI #51 allocates a [compatible bitmap](#compatible-bitmaps) in the display or current memory bitmap format. |
| IsWindow | USER #47 returns false for the absent dialog handle zero. Other HWND values trap. |
| OpenFile, _lread, _llseek, _lclose | KERNEL #74, #82, #84 and #81 access one [guest input](research/globe.md#following-the-bytes). Only the signed LONG seek result uses DX:AX. |
| GlobalReAlloc | KERNEL #16 grows an unlocked movable block in one selector with flags 0000h or 0042h. Preserves the handle, owner and old bytes. The host clears new bytes in both cases. |
| GetPaletteEntries, SetPaletteEntries | GDI #363 and #364 transfer bounded `PALETTEENTRY` records with three color bytes and a flags byte. The stock palette is read-only. |
| AnimatePalette | GDI #367 takes a palette, first index, count and far pointer. The Win16 void call updates [reserved display colors](research/vertigo.md#why-the-old-pixels-move). |
| Pie | GDI #26 takes a DC and eight signed coordinates. It draws a [counterclockwise sector](research/vertigo.md#geometry-and-controls) with matching solid pen and brush, returning BOOL in AX. |
| RealizePalette | USER #283 validates the DC and returns zero changed physical entries on this display. |
| CreateDIBitmap | GDI #442 decodes [indexed DIBs](research/globe.md#whose-pixels-are-these) with CBM_INIT and DIB_PAL_COLORS into owned bitmaps. |
| GetObject | GDI #82 writes a WORD entry count for a palette or a 14-byte BITMAP16 for a known bitmap. The scanline size is word-aligned and reflects guest depth. |
| BitBlt | Combine source/destination pixels using SRCCOPY, SRCAND, SRCPAINT or the supported brush-through-mask operation; preserve overlapping source pixels. Destination clipping applies, source clipping does not. |
| GetAsyncKeyState | Return zero for a signed virtual key. The guest sees no down or recently pressed input. |
| StretchDIBits | GDI #439 reads [separate DIB buffers](#stretchdibits) and copies the complete image at 1:1 with SRCCOPY. Returns the scanline count in AX. |
| SetStretchBltMode | GDI #7 changes the [stretch mode](#bitmap-stretch-mode) on one DC and returns its previous value in AX. |
| SetPolyFillMode | Select ALTERNATE (1, default) or WINDING (2) for this DC. Return the previous value or zero on invalid mode. |
| Polygon | Read checked signed vertices, fill according to the DC, close the selected cosmetic outline and preserve the current position. |
| CreatePolygonRgn / GetRgnBox | Copy 2–256 signed POINTs. Store full ALTERNATE or WINDING coverage. Report tight pixel bounds and region complexity. |
| RectInRegionOld / OffsetRgn | Query rectangular or polygonal coverage. Translate guest-owned regions with checked signed offsets. |
| CombineRgn / FillRgn | Intersect or subtract rectangles and polygon bands with aliased destinations. Paint using the explicit brush. Ellipse fills use existing approximate coverage. |
| LPtoDP / Polyline | Map signed points through the MM_TEXT origin. Stroke successive pairs with a solid copy pen of width 1–3 or a null pen. Preserve the current point. |
| FrameRgn | Apply an inside frame before DC clipping, using independent horizontal/vertical thicknesses of 1–256. See [Penrose measurements](research/penrose-regions.md). |
| LoadBitmap | Resolve a checked guest name/ordinal through NE directory/alias tables, decode an uncompressed DIB and allocate an owned bitmap. |
| CreateRectRgnIndirect / CreateEllipticRgnIndirect | Read a checked signed RECT and allocate bounded immutable device-coordinate geometry. Ellipse edges use the documented approximation. |
| SelectClipRgn | Copy geometry into the DC, or clear the explicit clip for handle zero; return region complexity. |
| SetTextColor / SetBkColor / SetBkMode | Retain per-DC attributes and return previous values. Text/background colors also expand zero/one bits of monochrome source bitmaps. |
| SetTextAlign | GDI #346 sets [per-DC alignment](#text-layout) and returns the previous flags in AX. |
| GetTextExtent | GDI #91 measures a counted run in logical units. Width goes in AX and height in DX. |
| TextOut | Align up to 256 counted bytes of [fixed status lettering](research/mountains.md) before origin translation and clipping. Honor opaque or transparent background. |
| PatBlt | Fill using the selected brush and PATCOPY, independently of ROP2; reject other operation codes. |
| AD_SND named calls | Report unavailable audio and null sound resources through the separate stateless implementation; no decoding, playback or audio handles. |

State is in [Win16ApiState.cs](../src/AfterDarker.Core/Win16/Win16ApiState.cs).
One instance per guest keeps handles, initialized heaps, versions, and clocks
independent. Making these mutable values static would allow one emulator or
test to affect another. The reusable [GuestGlobalBlocks](../src/AfterDarker.Core/Win16/GuestMemory16.cs)
registry supplies the handle lookup and lock-count mechanics.

## Common screen DCs

The [Win16 GetDC reference](https://www.pcjs.org/documents/books/mspl13/win/w3sdkr1/#:~:text=GetDC%28hWnd%29)
describes a five-entry common DC pool with default attributes on acquisition.
[ReleaseDC](https://www.pcjs.org/documents/books/mspl13/win/w3sdkr1/#:~:text=ReleaseDC%28hWnd%2C%20hDC%29)
returns a borrowed context to the pool. The pinned Open Watcom `win16.h`
declares the signatures at lines 4602 and 4649.

[Win16Drawing.ScreenDcs](../src/AfterDarker.Core/Win16/Win16Drawing.ScreenDcs.cs)
reserves guest handles 0680h–0684h per session. We support the
[NULL window request for the screen](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getdc).
No display, an unknown window or a full pool returns zero. Each borrow
shares the primary display's pixels and starts with fresh attributes.

| How the DC was obtained | Drawing target | Who retires the handle |
| --- | --- | --- |
| After Dark host | Session display | Host at disposal |
| GetDC(0) | Same display with independent DC state | ReleaseDC(0, hdc) |
| CreateCompatibleDC | Selected bitmap | DeleteDC or the supported DeleteObject alias |

Release drops the DC's selections. The selected objects and pixels survive.
An unmatched release returns zero. The [gateway tests](../tests/AfterDarker.Tests/Conformance/ScreenDcGatewayTests.cs)
cover state, ownership, reuse and exhaustion. [Library tests](../tests/AfterDarker.Tests/Conformance/SharedLibraryTests.cs)
allow a library to release its DC at WEP and reject a final leak.

## Display capabilities

The [Windows 3.0 SDK](https://www.pcjs.org/documents/books/mspl13/win/w3sdkr1/#:~:text=GetDeviceCaps%28hDC%2C%20nIndex%29)
describes the queries. The pinned Open Watcom `h/win/win16.h` supplies the
indices and Win16 signature. [Win16Drawing](../src/AfterDarker.Core/Win16/Win16Drawing.cs)
models one 24-bit RGB raster display for each registered surface.

| Index | Query | Guest answer |
| --- | --- | --- |
| 2 | TECHNOLOGY | 1 (DT_RASDISPLAY) |
| 8, 10 | HORZRES, VERTRES | Display width and height in guest pixels |
| 12, 14 | BITSPIXEL, PLANES | 24 bits per pixel in one plane |
| 104 | SIZEPALETTE | Zero hardware palette entries on a true-color display |

A compatible DC inherits the source display even if its selected bitmap
changes. CreateCompatibleDC(0) uses the first registered display. A memory
DC created without a display can still select a bitmap, but capability
queries require a display. Unknown HDCs and unsupported indices fail at the
gateway. The [far-call tests](../tests/AfterDarker.Tests/Conformance/DeviceCapsGatewayTests.cs)
check AX, preserved DX, stack cleanup and DC lifetime. [Aquatic Realm](research/ad-rsrc-investigation.md#display-checks-and-palette-preferences)
compares the returned dimensions with its After Dark module record.

## Logical palettes

The [Windows 3.0 SDK](https://www.pcjs.org/documents/books/mspl13/win/w3sdkr1/#:~:text=CreatePalette%28lpLogPalette%29)
specifies a logical palette handle on success and zero on failure. Open
Watcom `win16.h` lines 1725–1738 and 2232 describe the packed input.
The [decoder](../src/AfterDarker.Core/Win16/Win16Api.Palettes.cs) accepts
version 0300h and 1–256 entries. Each entry holds red, green, blue and a
flags byte. Preserve the bytes even when a flag affects their eventual
interpretation. A NULL pointer, unsupported header or exhausted pool returns
zero. Invalid guest memory stops at the gateway before publishing any handle.

The [pool](../src/AfterDarker.Core/Win16/Win16Drawing.Palettes.cs) uses 64
guest handles, 0640h–067Fh, between memory DCs and regions. These bounds
are host choices. The object owns its entries independently of the original
global block. CopyPaletteEntries provides detached diagnostic snapshots.
Creation leaves the DC and display unchanged. LivePalettes and PeakPalettes
track ownership, and shutdown rejects a leak. See the [gateway tests](../tests/AfterDarker.Tests/Conformance/PaletteGatewayTests.cs)
and [original lifetime trace](research/ad-rsrc-investigation.md#logical-palette-lifetime).

## Text layout

The [Win16 gateway tests](../tests/AfterDarker.Tests/Conformance/TextLayoutGatewayTests.cs)
exercise two Pascal calls. The pinned Open Watcom `h/win/win16.h` declares
`UINT WINAPI SetTextAlign(HDC,UINT)` and `DWORD WINAPI GetTextExtent(HDC,LPCSTR,int)`.
This matches the [SetTextAlign entry](https://github.com/wine-mirror/wine/blob/wine-10.0/dlls/gdi.exe16/gdi.exe16.spec#L251)
and [GetTextExtent entry](https://github.com/wine-mirror/wine/blob/wine-10.0/dlls/gdi.exe16/gdi.exe16.spec#L91).
We follow the 16-bit declaration for the previous alignment flags despite
the [Windows 3.0 SDK prose](https://www.pcjs.org/documents/books/mspl13/win/w3sdkr1/#:~:text=The%20defaults%20are%20TA_LEFT)
describing separate return words. The four argument bytes are removed
with `RETF 4` and DX survives. Invalid fields or HDC return FFFFh.

[TextAlignment16](../src/AfterDarker.Core/Win16/TextAlignment16.cs)
decodes three independent fields on the DC. Left, top and no update
are all zero. Right (2) subtracts the full advance, center (6) half.
Bottom (8) subtracts the cell height and baseline (24) the ascent.
With `TA_UPDATECP` (1), TextOut ignores x/y and uses the DC current point.
After success the pen moves by the full width for left alignment, its
negative for right, or zero for center. The current Y stays fixed.

[GetTextExtent](https://www.pcjs.org/documents/books/mspl13/win/w3sdkr1/#:~:text=GetTextExtent%28hDC%2C%20lpString%2C%20nCount%29)
reads the exact signed byte count through a checked far pointer. We
return zero for nonpositive counts and reject counts above 256, the
same ceiling as TextOut. The eight argument bytes are removed with
`RETF 8`. A positive count returns `(height << 16) | width`.

**Host adaptation.** Both paths use [StatusFont](../src/AfterDarker.Core/Rendering/StatusFont.cs),
a fixed 7×14 cell with a baseline 12 pixels below its top. Measurement
counts cells even for bytes with no drawing glyph. TextOut validates
the complete glyph run before painting. Alignment precedes translation
and clipping, so the same text always has the same extent even when only
part fits on the display. See the [Aquatic Realm trace](research/ad-rsrc-investigation.md#the-spawning-message).
There is no Windows font selection or claim of matching native metrics.

## CreateBitmap

[Win16 GDI #48](https://github.com/wine-mirror/wine/blob/wine-10.0/dlls/gdi.exe16/gdi.exe16.spec#L48)
takes two signed dimensions, a plane count, a bit depth and a far
pointer to initial bits. The [Windows 3.0 SDK](https://www.pcjs.org/documents/books/mspl13/win/w3sdkr1/#:~:text=CreateBitmap%28nWidth%2C%20nHeight%2C%20nPlanes)
describes the counts as BYTEs. Each takes a full Pascal word on the
stack. AQUA sets AL and pushes AX for each, so the dispatcher uses
only the low byte. The return is a handle in AX with `RETF 12`.

The [Win16 handler](../src/AfterDarker.Core/Win16/Win16Api.Bitmaps.cs)
accepts one plane, one bit per pixel and a null pointer. It checks
both pointer words and rejects other requests before allocating.
This is distinct from the existing C# helper that loads decoded
resources. The explicit format and the [compatible format](#compatible-bitmaps)
both feed the same bounded blank-bitmap allocator. Negative or oversized
dimensions fail with handle zero. For a zero dimension we return the
[stock bitmap](https://learn.microsoft.com/en-us/windows/win32/api/wingdi/nf-wingdi-createbitmap#remarks).
For a null bits pointer, Windows leaves the contents unspecified.
We zero-fill for reproducible runs.

See the [synthetic calls](../tests/AfterDarker.Tests/Conformance/CreateBitmapGatewayTests.cs)
and [AQUA working bitmap trace](research/ad-rsrc-investigation.md#working-bitmaps-and-the-first-pixel-read).

## Bitmap bits

[GetBitmapBits](https://www.pcjs.org/documents/books/mspl13/win/w3sdkr1/#:~:text=GetBitmapBits%28hBitmap)
and [SetBitmapBits](https://www.pcjs.org/documents/books/mspl13/win/w3sdkr1/#:~:text=SetBitmapBits%28hBitmap)
transfer the device format reported by GetObject. The Windows 3.0 SDK
specifies WORD-aligned scanlines. For the ABI, the pinned Open Watcom
`win16.h` lines 2368 and 2375 declare HBITMAP, a 32-bit byte count
(LONG for Get, DWORD for Set) and a far buffer pointer. The
[GDI #74](https://github.com/wine-mirror/wine/blob/wine-10.0/dlls/gdi.exe16/gdi.exe16.spec#L74)
and [#106](https://github.com/wine-mirror/wine/blob/wine-10.0/dlls/gdi.exe16/gdi.exe16.spec#L106)
gateways consume ten Pascal bytes and return the byte count in DX:AX.

**Host formats.** [PixelSurface](../src/AfterDarker.Core/Rendering/PixelSurface.BitmapBits.cs)
transfers top-down rows, with no DIB header or palette. The stride for
GetObject and both transfers is `2 × ceil(width × depth / 16)` bytes.

| Guest format | Row contents | Example for width 64 |
| --- | --- | ---: |
| Color, 24 bits | B, G, R per pixel | 192 bytes |
| Monochrome, 1 bit | Leftmost pixel in bit 7, black 0 and white 1 | 8 bytes |

The backing surface remains RGB. A read clears unused bits and padding in
the output. A write ignores them. The [handler](../src/AfterDarker.Core/Win16/Win16Api.BitmapBits.cs)
clamps requests to the bitmap size before touching the guest buffer.
A short write leaves all following components intact, even inside a pixel.
A single checked selector may hold up to 65,536 bytes. Crossing into a
second selector fails explicitly. Set reads the entire requested range
before mutating the surface. Invalid or stock handles, a null input to Set
and nonpositive transfer lengths return zero. A null Get output queries size.

**Evidence.** A test-only Windows GDI check on a 9×3 monochrome bitmap
returned its six-byte size for a null Get buffer and transferred prefixes
of one through six bytes, clamping longer requests. This guides our
short-transfer policy. [AQUA](research/ad-rsrc-investigation.md#mirrored-sprites-and-swimming-fish)
uses whole images. [Synthetic guest calls](../tests/AfterDarker.Tests/Conformance/BitmapBitsGatewayTests.cs)
exercise both formats, padding, partial bytes, high count and return words,
stack cleanup and out-of-range buffers.

## Compatible bitmaps

The [Windows 3.0 SDK](https://www.pcjs.org/documents/books/mspl13/win/w3sdkr1/#:~:text=CreateCompatibleBitmap%28hDC%2C%20nWidth%2C%20nHeight%29)
defines the format in terms of the bitmap selected at the instant of the
call. A display DC gives color. A fresh memory DC has a monochrome stock
bitmap, even if its parent is a color display. Selecting a color bitmap
changes subsequent requests back to color. GDI #51 consumes the HDC,
width and height with `RETF 6` and returns the new handle in AX.

[Win16Drawing](../src/AfterDarker.Core/Win16/Win16Drawing.Bitmaps.cs)
keeps the format with the owned pixels. The creator can delete its DC
before another DC selects the bitmap. GetObject reports one plane,
1 or 24 bits per pixel and `2 * ceil(width * depth / 16)` bytes per row.
Zero width or height returns the shared 1×1 stock bitmap, following
[documented GDI behavior](https://learn.microsoft.com/en-us/windows/win32/api/wingdi/nf-wingdi-createcompatiblebitmap#remarks).
This uses no guest-owned storage.

**Host adaptation.** The same bounded pool handles decoded resources and
blank allocations. It charges actual RGB24 storage for both formats,
limits each axis to 2,048, and returns zero on pool exhaustion. New
allocations start black. Each mask pixel stays pure black or white.

[The DC](../src/AfterDarker.Core/Win16/Win16DeviceContext.cs) allows
a 1:1 SRCCOPY from a black/white one-bit DIB into an owned monochrome
bitmap. Colors are decoded through the DIB palette before writing.
AQUA's first mask has white at index zero. Copying indices directly
would invert the mask. The entire input is validated before painting,
including clipped pixels. Other color conversions and general drawing
into one-bit targets remain guarded.

[Gateway and native comparison tests](../tests/AfterDarker.Tests/Conformance/MonochromeBitmapGatewayTests.cs)
check both palette orders, word-aligned rows, handle reuse and a black
sprite over a nonblack background. See the [linked run](research/ad-rsrc-investigation.md#the-monochrome-masks)
for the difference between a successful transfer and sprite composition.

## StretchDIBits

The [Windows 3.0 SDK](https://www.pcjs.org/documents/books/mspl13/win/w3sdkr1/#:~:text=StretchDIBits%28hDC%2C%20DestX%2C%20DestY)
describes separate pointers for the pixels and the BITMAPINFO. The
[GDI ordinal](https://github.com/wine-mirror/wine/blob/wine-10.0/dlls/gdi.exe16/gdi.exe16.spec#L295)
and pinned Open Watcom `win16.h` line 2383 give 32 Pascal argument bytes.
The guest pushes HDC, eight signed coordinates and extents, the bits and
info far pointers, usage and a DWORD raster operation. AX receives the
scanline count and the gateway performs RETF 32.

[Win16Api](../src/AfterDarker.Core/Win16/Win16Api.Bitmaps.cs) accepts
positive equal extents covering the entire source from (0, 0), DIB_RGB_COLORS
and SRCCOPY. The two ranges must each fit one checked guest segment.
[DibBitmapDecoder](../src/AfterDarker.Core/Rendering/DibBitmapDecoder.cs)
derives the table length and DWORD-aligned row stride from the header.
Both this path and packed resources share validation and conversion to
top-down RGB. The full image is decoded before changing the destination.

The destination DC selects the bitmap, origin and clip. Source colors
come from the DIB itself, including one-bit RGB tables. The stretch mode
does not affect a 1:1 transfer. As in the [modern GDI tests](../tests/AfterDarker.Tests/Conformance/StretchDibGatewayTests.cs),
we return the source height even for a clipped transfer. Repeating an
identical copy can change zero pixels and still succeed. The software
renderer records the changed count separately. See the [original guest
trace](research/ad-rsrc-investigation.md#the-sea-floor-on-the-guest-display)
for a color bitmap that survives both guest buffers being freed.

## Bitmap stretch mode

[GDI #7](https://github.com/wine-mirror/wine/blob/wine-10.0/dlls/gdi.exe16/gdi.exe16.spec#L7)
takes HDC and a signed mode, then returns with `RETF 4`. The pinned
Open Watcom `win16.h` lines 1506–1508 and 2381 give the numeric values
and signature. [Windows 3.1's DC defaults](https://bitsavers.trailing-edge.com/pdf/microsoft/windows_3.1/Microsoft_Windows_3.1_SDK_1992/PC28915-0492_Programmers_Reference_Volume_1_199204.pdf#page=101)
specify BLACKONWHITE (1). The [Windows 3.0 SDK](https://www.pcjs.org/documents/books/mspl13/win/w3sdkr1/#:~:text=SetStretchBltMode%28hDC%2C%20nStretchMode%29)
also defines WHITEONBLACK (2) and COLORONCOLOR (3).

[Win16Drawing](../src/AfterDarker.Core/Win16/Win16Drawing.Bitmaps.cs)
exchanges this attribute on the addressed DC. Selecting another bitmap
preserves it. A new DC starts at 1 even when created from a DC set to 3.
We return zero without mutation for an unknown DC or unsupported mode.
The setter performs no raster work. See the [gateway tests](../tests/AfterDarker.Tests/Conformance/BitmapFamilyGatewayTests.cs)
and [Aquatic Realm's first transfer request](research/ad-rsrc-investigation.md#the-first-stretchdibits-request).

## Palette selection

Each new display, screen or memory DC starts with DEFAULT_PALETTE. Stock
index 15 resolves to permanent guest handle 0208h. It costs no palette
slot and survives DeleteObject. CopyPaletteEntries returns a detached
snapshot of its 20 read-only entries or those of a live guest palette.

The [Windows 3.0 SDK](https://www.pcjs.org/documents/books/mspl13/win/w3sdkr1/#:~:text=SelectPalette%28hDC%2C%20hPalette)
allows a logical palette on multiple DCs of the same device. Each DC stores
its own handle and force-background flag. Selecting a palette returns the
previous handle even if it equals the requested handle. An invalid DC,
unknown palette or simultaneous use on another display returns zero and
preserves the old selection. Deleting or releasing a DC drops its selection.
An owned palette remains protected until its last selection is gone.

The [Win16 USER ordinal](https://github.com/wine-mirror/wine/blob/wine-10.0/dlls/user.exe16/user.exe16.spec#L281-L282)
and pinned Open Watcom `win16.h` line 2303 give the call signature.
Any nonzero BOOL requests background selection. We retain that flag for
inspection. The guest has no focus manager or hardware palette mapping.
Selection changes no RGB pixels. See the [gateway tests](../tests/AfterDarker.Tests/Conformance/PaletteGatewayTests.cs)
and [Aquatic Realm trace](research/ad-rsrc-investigation.md#palette-selection-and-the-sea-floor-key).

## wsprintf

[Win16Api.Wsprintf](../src/AfterDarker.Core/Win16/Win16Api.Wsprintf.cs)
implements USER #420 (`_wsprintf`) for ANSI literals, `%%` and `%u`.
Each `%u` consumes one unsigned 16-bit word and emits invariant decimal
digits. AX counts output bytes excluding the NUL. The [Windows 3.0 SDK](https://www.pcjs.org/documents/books/mspl13/win/w3sdkr1/#:~:text=wsprintf%20uses%20the%20C%20calling%20convention)
and the [original call site](research/ad-rsrc-investigation.md#the-sea-floor-bitmap)
agree on caller cleanup.

Our supported format fits in 255 bytes including NUL. At most 127 pairs
can each expand to five digits. We stage the result before one checked
guest write. Unsupported conversions, missing terminators and invalid
ranges fail before any output is written. The API has no buffer size
parameter. Only the guest segment boundary is known to the writer.
See the [gateway tests](../tests/AfterDarker.Tests/Conformance/WsprintfGatewayTests.cs)
for multiple values, stack bounds and a C call followed by Pascal.

## Private profile strings

The guest has no private INI files. For a named lookup,
[Win16Api](../src/AfterDarker.Core/Win16/Win16Api.cs) validates the section,
key and filename in guest memory. It copies the supplied default unless the
profile supplies that exact named setting. [Globe](research/globe.md) uses
one such setting to point at a verified read-only bitmap. The filename never reaches the host filesystem or registry.
This also applies when the caller supplies an absolute path. A NULL section
or key requests unsupported enumeration and stops at the gateway.

The [Windows 3.0 SDK](https://www.pcjs.org/documents/books/mspl13/win/w3sdkr1/#:~:text=GetPrivateProfileString%28lpApplicationName)
and pinned Open Watcom `h/win/win16.h` line 748 give the argument order and
signed capacity. For positive capacity reserve one byte for the NUL and
return the length without it. On truncation of a named value the 3.0 SDK
specifies AX = nSize. This choice differs from the [Win32 convention](https://learn.microsoft.com/en-us/windows/win32/api/winbase/nf-winbase-getprivateprofilestring)
of nSize − 1. The original helper's one-character input fits in full.

Our limits and choices are explicit. A nonpositive capacity returns zero
without writing. A NULL default means an empty string. Each input must
terminate within 255 bytes in its own segment. The gateway snapshots the
default bytes before one checked write, preserving high bytes and supporting
overlap. See the [guest call tests](../tests/AfterDarker.Tests/Conformance/PrivateProfileGatewayTests.cs)
and [original helper trace](research/ad-rsrc-investigation.md#vertical-retrace-and-the-screen-dc).

## Guest filenames

The [Windows 3.0 SDK](https://www.pcjs.org/documents/books/mspl13/win/w3sdkr1/#:~:text=GetModuleFileName%28hModule%2C)
describes a bounded pathname copy with truncation. The pinned Open Watcom
`win16.h` line 743 declares the instance, far buffer and signed 16-bit size.
The [guest file mapping](../src/AfterDarker.Runtime/GuestModuleFiles.cs)
associates a virtual ASCII pathname with each mapped instance. The lookup
works during DLL startup, before LoadLibrary can return that instance.

Our [gateway tests](../tests/AfterDarker.Tests/Conformance/ModuleFileNameGatewayTests.cs)
exercise these choices. Count the terminator against capacity and exclude it
from AX. A positive capacity of one writes only NUL. An unknown instance,
missing pathname or nonpositive capacity returns zero without a write.
Validate and write the actual bytes in one operation. Invalid destinations
fault before a partial copy. These edge policies have not been compared with
Windows 98. The observed helper call has room for the full string.

## Automatic data segment locks

The [Windows 3.0 SDK on LocalInit](https://www.pcjs.org/documents/books/mspl13/win/w3sdkr1/#:~:text=LocalInit%20calls%20the%20GlobalLock)
documents an implicit lock on the segment containing the local heap.
[Win16ApiState](../src/AfterDarker.Core/Win16/Win16ApiState.cs) publishes
the allocator and its enclosing DGROUP's initial count together. Each
guest has its own table keyed by selector. A failed or repeated LocalInit
cannot take another lock. A module can retain a segment lock across phases.

| KERNEL entry | One Pascal WORD, RETF 2 | AX result |
| --- | --- | --- |
| [#23 LockSegment](https://www.pcjs.org/documents/books/mspl13/win/w3sdkr1/#:~:text=HANDLE%20LockSegment%28wSegment%29) | Selector or FFFFh for caller DS | Selector after increment, or zero on failure |
| [#24 UnlockSegment](https://www.pcjs.org/documents/books/mspl13/win/w3sdkr1/#:~:text=BOOL%20UnlockSegment%28wSegment%29) | Selector or FFFFh for caller DS | Zero after the last release, otherwise one |

Only automatic data segments initialized by LocalInit participate. We use
the byte-sized count described by the SDK's GlobalFlags. Locking an unknown
selector or exceeding 255 returns zero. An unmatched unlock stops with a
diagnostic. These error policies have not been compared with Windows 98.
Releasing the last lock leaves the selector, mapped bytes, allocator and
individual LocalLock counts intact. The guest never relocates DGROUP.
We keep this state outside the resident-record borrow checks and dynamic
GlobalAlloc handle table. GlobalLock on an arbitrary image handle and
discardable segments remain outside this subset.

See the [two different startup sequences](research/ad-rsrc-investigation.md#automatic-data-segment-locks)
and the [synthetic far-call tests](../tests/AfterDarker.Tests/Conformance/SegmentLockGatewayTests.cs).

## Global allocations

[GuestGlobalBlocks.Heap.cs](../src/AfterDarker.Core/Win16/GuestGlobalBlocks.Heap.cs)
shares the existing handle registry. [IGuestSegmentPool](../src/AfterDarker.Core/Win16/GuestMemory16.cs)
owns the storage contract. See the [memory layout](architecture.md#dynamic-guest-storage).

| KERNEL ordinal | Pascal arguments in source order | Result |
| --- | --- | --- |
| 3 GetVersion | none | configured DWORD in DX:AX (default 0000:0A03) |
| 15 GlobalAlloc | flags WORD, bytes DWORD (high word pushed first) | HGLOBAL in AX or zero |
| 17 GlobalFree | HGLOBAL | zero in AX on success, original handle on failure |
| 18 GlobalLock | HGLOBAL | DX:AX holds the far pointer, CX repeats the selector |
| 19 GlobalUnlock | HGLOBAL | AX=0 for these nondiscardable heap blocks |
| 21 GlobalHandle | selector WORD | DX:AX holds selector:handle, both zero if absent |
| 111 GlobalWire | HGLOBAL | DX:AX holds selector:0000 or NULL |
| 112 GlobalUnWire | HGLOBAL | AX=1 on final release, otherwise zero |

Accept positive requests up to the pool's capacity with fixed or movable,
no-compact, no-discard, zero-init and share flags.
[GMEM_SHARE](#module-owned-global-memory) selects DLL ownership within the guest. All
linked images already use the same global heap. No other process gains access.
Zero bytes, insufficient consecutive selectors or insufficient page budget
return zero without allocating a partial block. Unsupported
flags including discardable stop at the gateway with the flag word.
All fresh storage is cleared even if the caller omitted ZEROINIT. A second
free cannot retire an unrelated resident record. After numerical handle
reuse the guest must treat its prior pointer as invalid.

The [Windows 3.0 SDK, GlobalHandle](https://www.pcjs.org/documents/books/mspl13/win/w3sdkr1/#:~:text=GlobalHandle(wMem))
and Open Watcom `win16.h` line 794 specify a DWORD return. Two examples for
the first data slot using **our guest encoding** follow.

| Allocation | HGLOBAL | GlobalLock DX:AX | GlobalHandle(0108h) DX:AX |
| --- | --- | --- | --- |
| Fixed | 0108 | 0108:0000 | 0108:0108 |
| Movable | 010C | 0108:0000 | 0108:010C |

Each guest selector uses an eight-byte GDT slot. Setting bit 2 in a movable
handle keeps it distinct from every valid selector. On x86 that bit would
select the LDT, which this guest does not have. The handle registry stores
the actual pointer. Reverse lookup asks the pool for the first selector
of the run, then checks the fixed and tagged keys for a live allocation.
Freeing the block removes every member's association immediately.
This bounded lookup excludes host records and resources. Those records can
share a selector and have separate handle contracts.

The [Windows 3.x lock-count clarification](https://ftp.zx.net.nz/pub/Patches/ftp.microsoft.com/MISC/KB/en-us/61/285.HTM)
explains why ordinary **movable and fixed** nondiscardable allocations
in protected mode take no counted GlobalLock. A selector stays valid if
Windows changes its descriptor's base. Our guest keeps the base stable.
Discardable objects and DGROUP are different cases. A fixed GlobalLock followed by GlobalUnWire, as
observed in Penrose, leaves zero locks. An unmatched unwire returns false.
Only explicit wires prevent freeing one of these blocks. See the
[Windows 3.0 Programmer's Reference, GlobalUnWire and GlobalWire](https://www.bitsavers.org/pdf/microsoft/windows_3.0/Windows_Programmers_Reference_1990.pdf#page=417).
Stable slots take the place of the historical relocation to low memory.
Host records and resource handles retain the original balanced-borrow checks
at every phase. Guest-owned blocks may survive draw calls but must be gone at
shutdown. GlobalHeap snapshots count requested bytes and successful operations.
The page budget includes rounding and is maintained separately by the pool.

### Module-owned global memory

In Win16 a GMEM_SHARE (2000h) allocation belongs to the module whose code
called GlobalAlloc. Its lifetime can extend through WEP. See Matt Pietrek,
[Windows Internals, global heap ownership](https://www.bitsavers.org/pdf/microsoft/windows_3.1/Pietrek_-_Windows_Internals_1993.pdf#page=127).
The flag is also called GMEM_DDESHARE. This runtime implements the module
lifetime rule only. There is no cross-process sharing or DDE.

1. [The gateway](../src/AfterDarker.Runtime/Calls/Win16ImportGateway.cs)
   supplies the return CS from the far-call frame. The CPU's current CS
   identifies our gateway and DS can belong to a different image.
2. [The heap](../src/AfterDarker.Core/Win16/GuestGlobalBlocks.Heap.cs)
   saves that code selector only on shared allocations. The linker assigns
   disjoint, stable code selectors to each image for the entire session.
3. After each successful WEP, the loader passes that image's code selectors
   to the heap. Matching live blocks go through the normal Free path, which
   invalidates their entire selector runs. [Marbles](research/marbles.md#board-lifetime) can recycle the underlying pages. Wired blocks still fail. Explicitly freed
   handles no longer carry ownership, even if their numbers are reused.

Frees counts successful block retirements. ModuleReleases and
ModuleBytesReleased isolate the unload subset without inventing GlobalFree
imports. Resident records and ordinary allocations never match a DLL.
The final zero-live-block invariant still catches an ordinary allocation leak.
See the [AQUA counts](research/ad-rsrc-investigation.md#the-184-bytes)
and [gateway tests](../tests/AfterDarker.Tests/Conformance/GlobalHeapGatewayTests.cs).

## One handle across multiple segments

The [standard-mode Win16 convention](https://devblogs.microsoft.com/oldnewthing/20171113-00/?p=97386%2F)
uses consecutive selectors spaced eight apart. GlobalLock and GlobalWire
return the start of the first segment. To reach the byte after `0108:FFFF`,
guest instructions must use `0110:0000`. A 16-bit offset increment alone
wraps to zero. A host copy still has to fit within one segment.

The runtime has 2,048 slots and a shared 16 MiB page budget. Each full
slice uses 65,536 bytes. The final descriptor ends at the last requested
byte even when the backing extends to the next 4 KiB page. A wire protects
the whole allocation. GlobalHandle returns the queried selector in DX and
the common HGLOBAL in AX, including for interior selectors. That interior
reply is our tested convention and has not been compared with Windows 98.
The handle alone authorizes GlobalFree. GlobalHeapSnapshot counts one
allocation and one free irrespective of the descriptor count.

The [gateway tests](../tests/AfterDarker.Tests/Conformance/MultiSegmentHeapTests.cs)
use actual guest instructions across a boundary and check every slice of
the [Aquatic Realm allocation](research/ad-rsrc-investigation.md#multi-segment-allocation).
The [pool tests](../tests/AfterDarker.Tests/Conformance/GuestSegmentPoolTests.cs)
cover fragmentation, exact budget recovery and an active stack in a later
slot. Compaction, relocation and resizing remain unimplemented.

## Import dispatch

[Win16Imports](../src/AfterDarker.Core/Win16/Win16Imports.cs) owns import identities,
synthetic addresses, and ABI metadata. [Win16ApiDispatcher](../src/AfterDarker.Core/Win16/Win16ApiDispatcher.cs)
uses [Win16ArgumentReader](../src/AfterDarker.Core/Win16/Win16ArgumentReader.cs) to
turn source-ordered words into named, typed arguments. The API implementation
need not know any register names.

Local heap methods have an additional input: `dataSelector` comes from the
gateway's snapshot of caller DS, not a Pascal stack argument. See
[Win16CallContext](../src/AfterDarker.Core/Win16/Win16CallContext.cs).
The prominent [heap guide](win16-local-heap.md) leads to
`Win16LocalHeap.Allocate/Lock/Unlock/Free` and tutorial 10's actual x86 writes.

[Win16ImportGateway](../src/AfterDarker.Runtime/Calls/Win16ImportGateway.cs)
coordinates that call. [Win16Stack](../src/AfterDarker.Runtime/Calls/Win16Stack.cs)
reads the frame and later advances SP/restores CS:IP.
[Win16RegisterConvention](../src/AfterDarker.Runtime/Calls/Win16RegisterConvention.cs)
writes word results to AX, DWORD/far-pointer results to DX:AX, and GlobalLock's
additional selector result to CX. LocalAlloc also returns its handle in CX.
Void signatures preserve AX/DX. See the
[runtime code map](runtime-code-map.md) for a complete worked stack example.

Tutorial 06 retains its smaller teaching implementation and sends its two
supported calls to the same Win16Api methods.

```text
Guest CALL FAR -> gateway -> decode arguments
                               |
                               v
                       Win16Api.Method(...)
                               |
                               v
                       ordinary C# result
                               |
                               v
                  write registers -> far return -> resume
```

`DosClock` remains separate: those are DOS interrupt services, not Windows
imports. Unsupported Windows calls still fail by name. Extracting these methods
originally retained a reservation-only heap; the Lasers increment now adds the
bounded allocator described above. Tutorial 09 adds only the four drawing
methods listed above. `Win16ApiState.Drawing` holds each guest's HDC registry;
[Win16DeviceContext](../src/AfterDarker.Core/Win16/Win16DeviceContext.cs) holds
the selected pen, selected brush and current point. `PixelSurface` owns pixel
storage; `CosmeticLineRasterizer` and `EllipseRasterizer` explain their respective
boundary stepping independently of API marshaling. See
[the drawing lesson](tutorial-09-mondrian-frames.md) for the tested rectangle
boundaries and the Win16 void-return distinction.

The direct [Win16ApiTests](../tests/AfterDarker.Tests/Unit/Win16ApiTests.cs) need
no emulator. Existing CPU/gateway tests verify the marshaling around the same
methods, and the opt-in tests exercise all sixteen supported original modules.

Zot! adds the `USER!GetCurrentTime` identity with zero Pascal argument bytes
and a DWORD return in DX:AX. Both it and `GetTickCount` bind to `Handler.Ticks`;
there is no second clock or additional timer service. Wine 10.0's
[Win16 USER declarations](https://raw.githubusercontent.com/wine-mirror/wine/wine-10.0/dlls/user.exe16/user.exe16.spec)
establish this alias. Public gateway tests check clock sharing, unsigned wrap,
register results and stack cleanup. See [Zot!'s execution notes](research/zot-execution.md).

Fade Away's Radar path adds no Windows API behavior. Its other styles import
Ellipse, Rectangle and PatBlt. Hard Rain implements Ellipse and Shapes adds
Rectangle; Gravity adds the PATCOPY subset of PatBlt. This does not
enable other Fade Away styles. Initial white pixels are supplied
by the host through `PixelSurface.LoadRgb`, not by a fake Windows call. See the
[Fade Away notes](research/fade-away-execution.md).

Hard Rain's `Ellipse` is GDI ordinal 24, with ten argument bytes and a BOOL in
AX. The default white brush and explicitly selected black brush have host-owned
identities; neither consumes the pen pool. `SelectObject` restores the correct
object kind by looking up the handle, not by guessing from the last drawing call.

Shapes adds GDI #66 CreateSolidBrush (four argument bytes, HBRUSH in AX) and
GDI #27 Rectangle (ten argument bytes, BOOL in AX). Both preserve DX and use the
existing far-return cleanup. `Win16Color` holds the RGB/PALETTERGB policy;
`Win16Drawing` owns separate bounded brush and pen handle pools. Playback results
and shutdown checks include both kinds. Stained Glass subsequently extends
FillRect to other explicit brushes. See [Shapes' evidence and limits](research/shapes-execution.md).
See [the pen/brush, aspect-ratio and raster walkthrough](research/hard-rain-execution.md).

## Bitmaps and silent sound helpers

[Win16Api.Bitmaps](../src/AfterDarker.Core/Win16/Win16Api.Bitmaps.cs) exposes the
typed API methods; [Win16Drawing.Bitmaps](../src/AfterDarker.Core/Win16/Win16Drawing.Bitmaps.cs)
owns storage, handle ranges and selection checks. The
[Gravity execution guide](research/gravity-execution.md) follows its retained
bitmap across short-lived DCs and explains the native-tested ROP3 mask formulas.

[UnavailableAfterDarkSound](../src/AfterDarker.Core/AfterDark/UnavailableAfterDarkSound.cs)
is static because it owns no devices, handles or queues. It implements eight
named SDK functions with consistent failure/null results. For [Clocks](research/clocks.md),
ADWLOADSOUNDFILE consumes one Pascal far pointer (four bytes), preserves DX,
and returns a null HSOUND in AX without reading a filename or opening a file.
These named helper imports use the same registry, argument reader and
far-return mechanism as ordinal Windows imports. Playback remains silent.

## POINT by value

Rainstorm introduces `PtInRect(const RECT FAR *, POINT)`. The rectangle parameter
is a pointer; the point is two signed words passed as one value. In guest memory
POINT stores X then Y. A Pascal caller pushes Y, then X, so the source-ordered
words given to the dispatcher are `rectangle selector, rectangle offset, Y, X`.
`Win16ArgumentReader.ReadPoint` produces `Point16(X, Y)` explicitly. The API
returns BOOL in AX, preserves DX, and removes eight argument bytes plus the
four-byte far return frame. See [the execution notes](research/rainstorm-execution.md)
for ABI sources and tests that catch coordinate swaps and invalid pointers.
