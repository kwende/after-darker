# Globe with the original Earth map

## Where the map lives

AD20 `GLOBE.AD` contains control and dialog resources. The actual map is
`AFTERDRK/BITMAPS/EARTH.BMP`, a separate 25,702-byte file. Its Windows
bitmap header describes 322×156 pixels, 4 bits per pixel, BI_RGB, with
16 colors. See [the manifest](../milestones/milestone-1.json) for the four
input hashes, including the same AD_RSRC and WIN87EM used by Clocks.

At S2:010B Globe calls GetPrivateProfileString for `After Dark` / `GlobeFile`
in `AD_PREFS.INI`. An empty result takes S2:0146, where lstrcpy copies an
error about a missing selection. The normal map path skips that error.

[GlobeProfile](../../src/AfterDarker.Runtime/Modules/GlobeProfile.cs)
preselects the verified Earth file by answering that one lookup with
`C:\AFTERDRK\BITMAPS\EARTH.BMP`. This is a virtual path. No INI file is
created, no file dialog is opened and no guest string reaches the host
filesystem. The original remains responsible for opening, interpreting and
projecting the bitmap. Custom maps and settings are deferred.

## Following the bytes

[File services](../../src/AfterDarker.Core/Win16/Win16Api.Files.cs) expose
one read-only input with a session-local cursor. The observed Win16
interfaces match the pinned Open Watcom `h/win/win16.h` declarations
(OFSTRUCT at 697, GlobalReAlloc at 800, file operations around 840).

| Original call site | Observed behavior |
| --- | --- |
| S2:1911 | OpenFile in read mode |
| S2:1DCC, 1DE2, 1E21 | Query current offset, read the 14-byte BMP header and 40-byte DIB header |
| S2:2148, 216B | Read the 64-byte color table and seek to byte 118 |
| S2:19C9 | GlobalReAlloc grows the 104-byte header and color table buffer to 12,584 bytes with flags 0042h |
| S2:2429, 1A3B | Read 25,584 bytes of packed map pixels into a separate block and close the file |
| S2:22DD | CreateDIBitmap receives a 156×156 projection with CBM_INIT and DIB_PAL_COLORS |

The source rows consume 164 bytes apiece after DWORD padding. The globe
rows consume 80 bytes apiece. This explains both sizes exactly.

```text
14 + 40 + 64 + 164 × 156 = 25,702 bytes on disk
     40 + 64 +  80 × 156 = 12,584 bytes in the output allocation
```

[GlobalReAlloc](../../src/AfterDarker.Core/Win16/GuestGlobalBlocks.Heap.cs)
supports growth of an unwired movable allocation within one selector.
The [segment pool](../../src/AfterDarker.Runtime/SegmentedGuest.DataSegments.cs)
maps only the additional pages and zeroes the entire newly visible tail,
including any padding in the old last page. The GDT limit, host range and
cached data registers must agree before the CPU resumes. The existing
handle, original data and owner survive. A failed size or budget check
leaves the original block live. Shrinking, relocation and multi-selector
growth are outside this path.

A separate LocalAlloc(0,1032) at S2:00E6 returns zero in the declared
1,024-byte local heap. The original stores that result at DGROUP:00A8
and proceeds through the verified path. The later 72-byte palette allocation
succeeds and is freed. No local heap growth override was needed.

## Whose pixels are these?

The original computes longitude, selects each source nibble and writes
the projected rows in guest memory. Its CreateDIBitmap call uses a WORD
table of logical palette indices. [The GDI shim](../../src/AfterDarker.Core/Win16/Win16Api.IndexedDib.cs)
resolves those indices against the selected palette, then passes the
colors and the **separate** pixel pointer to the existing DIB decoder.
The guest blits the result onto the display. The stock 20-entry table was
measured with GetPaletteEntries on the host's DEFAULT_PALETTE. Our true-color
display changes zero physical entries at RealizePalette. Historical palette
matching and hardware palette animation remain unverified.

The fixed controls are `2/40/0/0`. At S2:0EDA Globe takes control zero
as degrees per draw. It subtracts this angle and adjusts the result by
one turn. The former diagnostic value 32768 produced an invalid source
offset at S2:063E on draw two. Two degrees stays within the original wrap
logic. Control one drives screen movement. The host applies no rotation.

## Verification

The [private tests](../../tests/AfterDarker.Tests/LocalLibraries/GlobeTests.cs)
capture each 156×156 face using the original BitBlt coordinates. At 640×480,
draws 1–180 were all distinct and draw 181 exactly matched draw 1 after
removing translation. A diagnostic run took about 62 seconds for those
181 draws. The first draws each took roughly 512,000 guest instructions.
The production budget is one million per invocation. Each of 320×240,
640×480 and 800×600 showed the same first projection, released all 55
global allocations and finished CLOSE and WEP. Four unload releases
accounted for the familiar 184 bytes. The full-turn test measures the
guest's output, not historical hardware speed or a reference Windows image.

```powershell
$env:AFTER_DARKER_WIN98 = (Resolve-Path ad/windows98-2026-09-20).Path
dotnet test --project tests/AfterDarker.Tests -c Release -p:TestLocalLibraries=true --filter "FullyQualifiedName~GlobeTests"
```

[Public synthetic tests](../../tests/AfterDarker.Tests/Conformance/GlobeGatewayTests.cs)
exercise the Pascal stack, signed seeks, file bounds, segment growth, palette
transfers and color mapping without proprietary inputs. See [Ocuvera](../ocuvera-integration.md#globe)
for discovery and rotation.
