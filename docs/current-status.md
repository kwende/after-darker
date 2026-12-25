# Current Status

## December 24, 2026 - Marbles joins the Ocuvera rotation

**30 supported originals, 25 of 26 milestone selections.** The owner
paused expansion here. Flying Toasters Pro remains parked. The
[Milestone 1 manifest](milestones/milestone-1.json) passes the metadata
audit over 58 paths. No guest files or captures are distributed.

[AD20 Marbles](research/marbles.md#board-lifetime) makes five DOS requests
at DLL entry and reads the date and time twice. As marbles stack up,
many small global allocations make individual draws expensive. This
profile reuses idle pages under the same memory budget, limits the guest
to 768 dynamic slots and allows 8,192 service exits. Its original code
requests a fresh board with `RESTART_ME`. The player closes and disposes
the guest before starting the next board on the same worker. At the
deterministic draw 4,435, shutdown retired all 14,754 allocations.

A seven-minute 640×480 live worker run observed two guest-requested
restarts. The last new image arrived at draw 16,992. Stop completed in
97 ms with no live blocks. These are local measurements.

Release built without warnings. All 623 public tests, 39 local library
tests and 21 Ocuvera tests passed. The standalone WPF check and
[published single-file saver](ocuvera-integration.md#marbles) both
passed playback and restart. Offscreen rotation covered all 30 originals
with one mirror. A targeted overnight check exercised Vertigo and Marbles.
The previous build was backed up. Installation was queued on normal exit
of the running saver. The published build is the verified package here.

## December 24, 2026 - Marbles draws and shuts down in a diagnostic session

[Marbles](research/marbles.md#the-nine-interrupts) made five DOS calls
during DLL entry and read two date/time pairs in INITIALIZE. Only its
private profile now expects nine interrupts. The 640×480 diagnostic ran
600 draws, then a separate 3,600 draws with 3,596 changed images and
793 successful resizes. Both runs shut down with zero live global blocks.
All 615 public tests and the new private Marbles test passed. No additional
runtime failure surfaced. Verify live playback and sizing before adding a
production profile and testing Ocuvera rotation. Installation is unchanged.

## December 24, 2026 - Marbles returns success from INITIALIZE

[Marbles](research/marbles.md#the-first-resize) advanced from 597 to 1,157
completed imports. GlobalReAlloc now accepts zero flags for in-place growth.
All 16 resizes returned their original handles. INITIALIZE returned AX=0
and no global locks remained. The session then rejected 9 module interrupts
against the diagnostic profile's provisional 7. Trace those interrupts
before revising the expectation. We stopped before BLANK and DRAWFRAME.
Release built cleanly and all 615 public tests passed. No change to rotation
or installation.

## December 24, 2026 - Marbles passes the three memory checks

[AD20 Marbles](research/marbles.md) passed the global, GDI and USER checks.
The latter two use one resident guest page per system instance and balanced
LoadLibrary, GlobalSize and FreeLibrary calls. Release built cleanly and
all 614 public tests passed. The diagnostic run advanced from 48 to 597
completed calls. Initialization stopped in AD_RSRC at GlobalReAlloc with
handle 02ACh, 16 bytes growing to 32, flags 0000h. No frame, shutdown or
Ocuvera support is claimed. The installed Vertigo build is unchanged.

## December 24, 2026 - Vertigo cycles colors in place

[AD20 Vertigo](research/vertigo.md) passed RealizePalette, then requested
an indexed solid brush. The original cycles 235 reserved entries. A separate
per-pixel palette reference lets AnimatePalette change the picture after
the original brush has been deleted. A copied RGB image still crosses the
presentation boundary. The selected revision runs from `VERTIGO.AD` alone.

The 640×480 run completed 24,000 draws. Its 7,790 palette changes were
interspersed with ellipses, pie wedges and wide rectangles. The fixed
controls are 2/90/100/20. The guest frees a local buffer during CLOSE,
then rebuilds it. After WEP we identify and retire that final fixed
948-byte allocation separately from guest frees. Other profiles retain
the strict local heap check.

Release built without warnings. All 612 public tests, 35 private tests and
21 Ocuvera tests passed. Original-code tests at three sizes verified visible
recoloring on a draw with no other GDI call. The WPF player presented
30 frames, restarted and shut down cleanly. The [installed x64 saver](ocuvera-integration.md#vertigo)
passed offscreen rotation for **29 originals** after a verified backup. Physical placement, idle
activation and historical raster fidelity remain unverified.

**24 of 26 milestone selections** are supported. The next older original
is [Marbles](research/after-aquatic.md#other-leads). Investigate why AD_RSRC
queries GlobalSize after LoadLibrary returns 2 for GDI.EXE. Flying Toasters
Pro remains parked.

## December 24, 2026 - Globe projects the original Earth map

[AD20 Globe](research/globe.md) looks up `GlobeFile` in `AD_PREFS.INI`.
The earlier lstrcpy call belonged to the missing-map error path. One fixed
answer gives Globe read-only access to the original external `EARTH.BMP`.
Its own code reads the map, grows a movable block and projects the indexed
pixels. The shared runtime now handles these file, heap and palette calls.
Custom map selection and settings are deferred.

With two degrees per draw, 180 distinct projections at 640×480 returned
exactly to the first face on draw 181. The diagnostic run took about 62
seconds. Tests at three sizes released all 55 global allocations each time.
Release built cleanly. All 608 public, 32 private shared-library and 21
Ocuvera tests passed, as did WPF playback, restart and shutdown.

The queued Clocks and Aquatic Realm update completed. The subsequent
[Globe build](ocuvera-integration.md#globe) was installed with a verified
backup. The installed saver passed native verification and offscreen
rotation of all **28 originals**, including **23 of 26 milestone selections**.
Unattended idle activation and physical display placement remain unverified.
Retest Vertigo's RealizePalette call with the new palette support.
Marbles also remains. Flying Toasters Pro is parked.

## December 24, 2026 - Clocks joins the rotation

[AD20 Clocks](research/clocks.md) uses the same original AD_RSRC and WIN87EM
as Aquatic Realm. Live DOS time is sampled once per draw. The original
hands followed scripted minute changes and converged at midnight at three
resolutions. Two-pixel LineTo reuses the polyline stroke. Sound-file loading
returns a null handle. A three-minute live run completed 7,779 draws with
3,980 image changes and no outstanding blocks.

Release built cleanly. All 603 public, 28 private shared-library and 21
Ocuvera tests passed. WPF playback, restart and close passed. [The published
x64 saver](ocuvera-integration.md#clocks) passed native verification and
offscreen rotation, mirroring and restart with 27 originals. The combined
Clocks and Aquatic Realm update passed rehearsal and was queued for the
running System32 saver to exit. This records published playback separately
from installation and unattended idle activation.

**22 of 26 milestone selections** are supported. Globe, Marbles and Vertigo
remain among the older originals. The owner parked Flying Toasters Pro.

## December 24, 2026 - Clocks is the next candidate

[Probes of the five remaining originals](research/after-aquatic.md) found
that Clocks reuses Aquatic Realm's helper pair and unloads the same 184 bytes.
In an isolated build, silent sound-file failure and a one-pixel approximation
for a two-pixel pen produced a moving clock with frozen hands. Advancing the
DOS date and time during drawing made the hands follow the test clock over
two minute boundaries. Both 1,300-draw trials shut down cleanly. The production
registry and milestone count are unchanged.

## December 24, 2026 - Aquatic Realm joins the supported collection

[GMEM_SHARE ownership](win16-implementations.md#module-owned-global-memory)
explains the 184 bytes. The gateway preserves the original return CS.
After successful WEP, the loader retires shared allocations made from that
image's code. The four blocks survive until their respective DLL unloads.
The final zero-live-block check still applies. The private tests account for
742 allocations, 738 explicit frees and four loader releases at all three sizes.

[The production profile](research/ad-rsrc-investigation.md#the-184-bytes)
uses the original AQUA, AD_RSRC and WIN87EM files. Discovery checks all
three revisions. The player shows the original spawning image during
initialization. A three-minute live-clock run reached 4,897 draw calls and
682 image changes. Stopping during loading, WPF readback, restart and close
passed. Audio remains silent.

Release built cleanly. All 599 public tests, 42 focused checks and 21 Ocuvera
tests passed. [The published single-file saver](ocuvera-integration.md#aquatic-realm)
passed native verification, 26 offscreen originals with one shared mirror,
rotation, restart and shutdown. This brings the milestone to **21 of 26**.
Installation is tracked separately because the prior System32 saver was
running. Local build outputs, private originals and captures remain ignored.

## December 24, 2026 - Aquatic Realm animates fish

[GDI #74 and #106](win16-implementations.md#bitmap-bits) transfer packed
bitmap bytes. The original AD_RSRC #141 mirrors all 36 color images and
36 one-bit masks. The [full guest run](research/ad-rsrc-investigation.md#mirrored-sprites-and-swimming-fish)
verified every source and mirror, then completed INITIALIZE, BLANK and
repeated DRAWFRAME at 320×240, 640×480 and 800×600. At 640×480 the striped
fish matches the original reflected poses pixel for pixel at three
positions. A longer diagnostic run completed 1,800 draws.

Only the private AQUA profile raises INITIALIZE to 8,192 service exits
and 15 seconds of accumulated native time. It retains 7,500,000 instructions
per invocation. Its seven root startup interrupts include four vector
services. The other profiles keep their budgets.

**Earlier diagnostic blocker.** CLOSE and all three WEP calls returned. The final
heap check found four shared startup blocks totaling 184 bytes. Global
allocation counts were stable from draw 300 through 1,800. The subsequent
[ownership investigation](research/ad-rsrc-investigation.md#the-184-bytes)
resolved this stop without weakening the shutdown check.

Release built with zero warnings and errors. All 595 public tests and
40 focused checks passed, including smoke runs for the 25 supported
originals. The private AQUA tests assert the precise shutdown failure.
Captures and original files stay local.

## December 24, 2026 - Aquatic Realm allocates working masks

[GDI #48 CreateBitmap](win16-implementations.md#createbitmap) now handles
empty, single-plane, one-bit bitmaps through the existing bounded pool.
AQUA creates a working color bitmap and mask for each of the two plant
poses. All four targets are distinct and all 73 loaded images still
match their resources at 320×240, 640×480 and 800×600.

[The stop in this earlier run](research/ad-rsrc-investigation.md#working-bitmaps-and-the-first-pixel-read)
was **GDI #74 GetBitmapBits** in AD_RSRC #141 at S2:4537. It requests
12,288 bytes from the first 64×64 color plant. Static inspection shows
a horizontal reversal loop followed by GDI #106 SetBitmapBits. The
[subsequent trial](research/ad-rsrc-investigation.md#mirrored-sprites-and-swimming-fish)
verified the reflection and reached playback.

Release built without warnings or errors. All 585 public tests and
40 focused checks passed, including the 25 supported originals. The
milestone audit passed. Execution limits and installation are unchanged.

## December 24, 2026 - Aquatic Realm loads the sprites and masks

[GDI #51 CreateCompatibleBitmap](win16-implementations.md#compatible-bitmaps)
now uses the source DC's current bitmap format. AD_RSRC creates each
one-bit mask using a temporary memory DC, deletes that DC, then selects
the new bitmap into the working DC for StretchDIBits. The DIB palette
determines the colors even when index zero means white.

[All 73 offscreen bitmaps](research/ad-rsrc-investigation.md#the-monochrome-masks)
matched the decoded files at 320×240, 640×480 and 800×600. The sea floor
is followed by 36 color sprites and 36 masks. GetObject reports one
plane and one bit per pixel for mask 700. No sprite has appeared on
the display yet.

That run stopped at GDI #48 `CreateBitmap(64, 64, 1, 1, NULL)` at
AQUA S2:04A5. The [following run](research/ad-rsrc-investigation.md#working-bitmaps-and-the-first-pixel-read)
verified two successful calls.

The longer diagnostic profile allows 7,500,000 instruction visits.
Only its INITIALIZE call opts into 6,144 service exits and ten seconds
of accumulated native time. Existing profiles retain their limits.
Release built without warnings or errors. All 577 public tests and 40
focused checks passed, including the 25 supported originals, 1,200 Penrose
draws at three sizes and 3,600 Mountains draws at two sizes. The milestone
audit passed.

## December 24, 2026 - Aquatic Realm draws the message and loads two plant sprites

[GDI #346 SetTextAlign and #91 GetTextExtent](win16-implementations.md#text-layout)
share the status font with TextOut. Alignment belongs to each DC. The
fixed host font gives AQUA's 56-byte message a 392×14 extent. The guest
saves that much of the display, then draws cyan text at the top left.
At 320×240 it clips. At 640×480 and 800×600 the entire line fits.

[The original helper](research/ad-rsrc-investigation.md#the-spawning-message)
transfers images 1000 and 1100 to offscreen bitmaps. Both show seaweed
despite the resource table's fish labels. Independent inspection of the
two matching masks finds 32 black pixels inside each silhouette. AQUA
contains paired SRCAND and SRCPAINT calls. Their execution is unproven.

That run stopped at `CreateCompatibleBitmap(0602h, 64, 64)` at AD_RSRC
S2:1851 for mask 700. Its private probe budget increased from 300,000
to 500,000 visits. The [longer run](research/ad-rsrc-investigation.md#the-monochrome-masks)
now verifies the mask transfer.

Release built without warnings or errors. All 572 public tests and 37
focused checks passed, including the 25 supported profiles, 1,200 Penrose
draws at each of three sizes and 3,600 Mountains draws at each of two
sizes. The milestone audit passed.

## December 24, 2026 - Aquatic Realm draws the sea floor

[GDI #439 StretchDIBits](win16-implementations.md#stretchdibits) copies
a complete uncompressed RGB DIB at 1:1 with SRCCOPY. The decoder accepts
separate checked information and pixel buffers. The gateway returns the
scanline count in AX and removes 32 argument bytes.

At 320×240, 640×480 and 800×600 the original helper transferred 64 rows,
freed both temporary buffers and left an independent 192×64 bitmap.
[AQUA tiled it across the guest display](research/ad-rsrc-investigation.md#the-sea-floor-on-the-guest-display)
using two, four and five BitBlt calls respectively. The probe independently
checked every tile pixel against DIB #1900 and verified the complete display.

This run stopped at GDI #346 SetTextAlign at AQUA S2:0BE7 with flags
zero and the status message in memory. The [subsequent run](research/ad-rsrc-investigation.md#the-spawning-message)
verified text output.

Release built with zero warnings and errors. All 558 public tests and 32
focused checks passed, including the 25 supported profiles, the linked
runs, 1,200 Penrose draws at each of three sizes and 3,600 Mountains
draws at each of two sizes. The milestone audit passed.

## December 24, 2026 - Aquatic Realm requests its first DIB transfer

[GDI #7 SetStretchBltMode](win16-implementations.md#bitmap-stretch-mode)
now returns the previous mode and stores the requested mode on one DC.
In the [linked runs](research/ad-rsrc-investigation.md#the-first-stretchdibits-request),
AD_RSRC set COLORONCOLOR on the first memory DC and received BLACKONWHITE.
After two GlobalLock calls the original helper reached **GDI #439
StretchDIBits** at S2:192C. All three resolutions logged 234,496
INITIALIZE instructions under the existing private budget.

The new postmortem check reads the pending Pascal frame and follows
both far pointers. The 104 bytes of bitmap information and 6,144 packed
pixel bytes match AQUA's sea floor resource #1900 and decode correctly.
See the later completed copy and guest display proof above. No profile
or installation changes.

Release built with zero warnings and errors. All 532 public tests and
32 focused checks passed, including all 25 supported profiles, the
three Aquatic Realm runs and Penrose and Mountains endurance checks.
The milestone audit passed.

## December 24, 2026 - Aquatic Realm loads the sea floor

The gateway now supports [far C calls](runtime-code-map.md#far-c-calls).
It reads fixed arguments in increasing address order, supplies extra
words on demand and returns with plain RETF. The caller removes its own
arguments. [USER #420 wsprintf](win16-implementations.md#wsprintf) handles
ANSI literals, `%%` and unsigned 16-bit `%u`. Unsupported formats fail
before any output is written.

At 320×240, 640×480 and 800×600, [AD_RSRC formatted key 700](research/ad-rsrc-investigation.md#the-sea-floor-bitmap),
returned AX=3 and removed its ten argument bytes. The DLL looked up
DIB #1900 itself. At the new stop, its copied header, color table and
6,144 pixel bytes matched the resource. It selected a 192×64 bitmap
into the first memory DC and requested **GDI #7 SetStretchBltMode**
at S2:18AB. See the subsequent COLORONCOLOR result above.

The second RESINFO scan exceeded 200,000 visits. Only the private
probe's budget was raised to 300,000. All three runs logged 234,456
INITIALIZE instructions. Drawing, completed initialization and shutdown
remain unproven. The catalog and Ocuvera installation are unchanged.

Release built with zero warnings and errors. All 528 public tests and
32 focused checks passed. Coverage included all 25 supported profiles,
1,200 Penrose draws at three sizes and 3,600 Mountains draws at two
sizes. The milestone audit passed.

## December 24, 2026 - Aquatic Realm reaches the sea floor key

GetStockObject(15) returns a permanent DEFAULT_PALETTE handle. USER #282
[SelectPalette](win16-implementations.md#palette-selection) exchanges
each DC's selection and returns the previous handle. An owned palette
cannot be deleted while any DC still has it selected.

At 320×240, 640×480 and 800×600, [AD_RSRC selected the stock palette](research/ad-rsrc-investigation.md#palette-selection-and-the-sea-floor-key)
twice. The previous handle matched both times, so the helper skipped
RealizePalette. AQUA selected a 76×70 bitmap into its second memory DC.
All three runs reached `wsprintf(buffer, "%u", 700)` at AD_RSRC S2:05D6.
The DLL removes ten argument bytes. See the subsequent C return above.

AQUA's RESINFO table maps this sea floor key to DIB #1900 at our 24-bit
display depth. A [separate probe](research/ad-rsrc-investigation.md#isolated-bitmap-lookup)
supplied each of the 193 bitmap IDs to the original DLL. It located each
resource and skipped its BMP header. Our existing decoder read all 193.
At that stage the normal run had yet to complete the lookup. No catalog
or installation changes.

Release built with zero warnings. All 513 public tests and 32 focused
checks passed, including all 25 supported profiles and the Penrose and
Mountains endurance runs. The milestone audit passed.

## December 24, 2026 - Aquatic Realm reaches the default palette

[GetDC(0) and ReleaseDC](win16-implementations.md#common-screen-dcs)
now borrow and release a guest screen DC with independent drawing state
over the shared display pixels. The runtime tracks these handles separately
from memory DCs and checks for leaks after the final library WEP.

At 320×240, 640×480 and 800×600, original AD_RSRC borrowed the screen DC,
calculated 24-bit depth and released it. The [linked session](research/ad-rsrc-investigation.md#resource-table-and-stock-palette)
then loaded, locked, unlocked and freed AQUA's 4,752-byte RESINFO table.
The default 50,000 instruction limit expired in a string comparison.
The private Aquatic Realm profile was raised to 200,000 visits per call.
All three runs logged 114,513 INITIALIZE instructions before the same stop.

After creating a compatible memory DC, AD_RSRC requested stock object
15 at S2:27EA. The next SelectPalette call was then visible only in
disassembly. See the later palette selection result above.
The catalog and installation are unchanged.

Release built with zero warnings. All 507 public tests and 30 focused
private checks passed. Coverage included successful and deliberately
leaking helper shutdown, all 25 supported profiles, the three Aquatic
Realm probes, 1,200 Penrose draws at three sizes and 3,600 Mountains
draws at two sizes. The milestone audit passed.

## December 24, 2026 - Aquatic Realm reads its palette preference

KERNEL #128 [GetPrivateProfileString](win16-implementations.md#private-profile-strings)
now handles named lookups with no guest INI files. It copies the caller's
default to checked guest memory without consulting the host filesystem.

At 320×240, 640×480 and 800×600, [original AD_RSRC #56](research/ad-rsrc-investigation.md#vertical-retrace-and-the-screen-dc)
parsed the default `"1"` for `[Palette] VerticalRetrace` and returned true.
The helper subsequently calculated a depth of 24 bits from BITSPIXEL and
PLANES, allocated and locked two small blocks, then called **USER #66
GetDC(0)** at S2:3232. At this stage INITIALIZE stopped there. The helper has two
VGA retrace polling loops. Neither executed during the traced INITIALIZE.

The next step was to pair a temporary guest screen DC with ReleaseDC
and trace the helper's display check.

Release built with zero warnings. All 500 public tests and 30 focused
private checks passed, including all 25 supported profiles and the
Penrose and Mountains endurance checks. The three Aquatic Realm tests
also passed with the added string and retrace assertions. The milestone
audit passed.

## December 24, 2026 - Aquatic Realm passes both display checks

[GetDeviceCaps](win16-implementations.md#display-capabilities) now reports
guest width, height, raster technology, bits per pixel and plane count.
Compatible DCs retain display properties across bitmap selection. Other
indices stop with the requested index and HDC.

At 320×240, 640×480 and 800×600 the [original linked run](research/ad-rsrc-investigation.md#display-checks-and-palette-preferences)
queried width and height, matched both against AD_MODULE and took the
success branch at AQUA S3:06B9. At this stage INITIALIZE stopped at **KERNEL
#128 GetPrivateProfileString** at AD_RSRC S2:17D6. Original export #56
asks for `[Palette] VerticalRetrace` in `AD_PREFS.INI` with default `"1"`.
The next step was to model an absent guest setting and trace how the
helper uses the returned string.

Release built with zero warnings. All 482 public tests and 30 focused
private checks passed, including the three Aquatic Realm runs, all 25
supported profiles, 1,200 Penrose draws at each of three sizes and 3,600
Mountains draws at each of two sizes. The milestone audit passed.

## December 24, 2026 - Aquatic Realm passes its large allocation check

One [global allocation](win16-implementations.md#one-handle-across-multiple-segments)
can now span consecutive 64 KiB segments within the same 16 MiB page
budget. A single handle owns every slice, including the shorter final
segment. Public guest code exercised reads and writes across a selector
change. Other tests covered fragmentation, bounds, zeroing on reuse,
whole-block wiring, release and budget recovery.

In the [original linked run](research/ad-rsrc-investigation.md#multi-segment-allocation)
at all three resolutions, AQUA obtained and immediately freed its
1,053,624-byte block. It skipped GlobalCompact and returned from original
AD_RSRC #34. At this stage INITIALIZE stopped at **GDI #80 GetDeviceCaps(HORZRES)**
in AQUA S3:0693.

Release built with zero warnings. All 470 public tests and 30 focused
private checks passed. These included all 25 supported profiles, Penrose
at 1,200 draws at each of three sizes, Mountains at 3,600 draws at each
of two sizes, and the three diagnostic Aquatic Realm cases.

## December 24, 2026 - Aquatic Realm enters INITIALIZE

The [linked session test](research/ad-rsrc-investigation.md#automatic-data-segment-locks)
now runs the original WIN87EM, AD_RSRC and AQUA startups through successful
returns in order. LocalInit publishes one lock on the enclosing data
segment. AD_RSRC releases it. AQUA takes an additional LockSegment(-1)
and releases one lock, leaving one on its own DGROUP. Both use the same
KERNEL #24 handler. The count is independent of allocations inside the heap.

PREINITIALIZE passes the module's compatibility check. At 320×240,
640×480 and 800×600 the 24-bit [INITIALIZE calculation](research/ad-rsrc-investigation.md#aquatic-realm-reaches-initialize)
requests 1,053,624 bytes at AQUA S2:0182. The former single-segment
GlobalAlloc limit triggered the fallback. AQUA allocated and locked 1,024
bytes, then reached **KERNEL #25 GlobalCompact** at S2:01BA.
See the subsequent multi-segment result above.

Release built with zero warnings. All 462 public tests and 30 focused
private checks passed, including a smoke run of all 25 profiles, three
1,200-draw Penrose runs, two 3,600-draw Mountains runs and the three AQUA
probes. The optional longer live soak was stopped separately. The
milestone identity audit still reports 20 of 26 supported.

## December 24, 2026 - AD_RSRC creates a logical palette

GDI #360 CreatePalette now owns a checked copy of the caller's entries.
In the [Aquatic Realm run](research/ad-rsrc-investigation.md#logical-palette-lifetime)
AD_RSRC receives handle 0640h, releases the temporary 1,028-byte input and
returns from its timing routine. This run first stopped at **KERNEL #24
UnlockSegment(-1)** at S1:0063. It targets the current data segment.
The next instruction sets AX=1. See the later startup result above.

An isolated test exercised the original palette creation and cleanup routines.
The palette outlived its source buffer. DeleteObject released it, and the
helper freed its remaining 512-byte block and cleared its palette globals.
See the subsequent selection result above. Palette realization, animation
and indexed rendering remain open.
The Release build succeeded with zero warnings. All 458 public and 25
private tests passed, including the 25-profile smoke run and three 1,200-draw
Penrose checks. No profile or installation changes.

## December 24, 2026 - AD_RSRC reaches CreatePalette

KERNEL #49 GetModuleFileName now returns a [virtual guest path](win16-implementations.md#guest-filenames)
for an instance, including during its startup. In the [Aquatic Realm trace](research/ad-rsrc-investigation.md#filename-and-palette-setup)
AD_RSRC gets its own 22-character pathname, allocates and frees 35,000 bytes,
then allocates and locks 512 and 1,028 bytes. That run stopped at GDI #360
CreatePalette in AD_RSRC S2:3BE6. An isolated run verified the filename
bytes and the pending palette's version 0300h and 256 zeroed entries.
Aquatic Realm's own startup and drawing remain unverified. The supported
catalog and Ocuvera installation are unchanged. All 447 public and 24 private
tests passed, including playback and shutdown on all 25 supported profiles
and 1,200 Penrose draws at each of three resolutions.

## December 24, 2026 - AD_RSRC allocates its filename buffer

The [global heap](win16-implementations.md#global-allocations) supports
nondiscardable movable blocks, guest-scoped sharing and KERNEL #21
GlobalHandle. Fixed blocks keep Penrose's handle-equals-selector contract.
The [Aquatic Realm trace](research/ad-rsrc-investigation.md#movable-filename-buffer)
now passes GlobalAlloc(2042h, 81) and GlobalLock. AD_RSRC stores 0108:0000
for handle 010Ch and reaches **KERNEL #49 GetModuleFileName** at S1:15AC.
The helper requests its own filename with an 80-character limit. This
initial run stopped there. See the subsequent filename result above.

A separate experiment ran the original allocation and release routines
on the same pointer. GlobalHandle recovered the handle and GlobalFree
retired the block. All 436 public and 23 private tests passed, including
the 25-profile smoke check and Penrose's 1,200-draw runs at three sizes.
No change to the supported catalog or installation.

## December 24, 2026 - Original WIN87EM runs in the Aquatic Realm guest

The [paired tests and trace](research/ad-rsrc-investigation.md#original-win87em)
show why two kinds of linking matter. Both callers import the same original
WIN87EM #1. Its startup succeeds once. KERNEL #95 LoadLibrary returns the
existing guest instance. Without the DLL the call returns 2 and AD_RSRC
still attempts #1. With it, the original BX=0 and BX=3 calls both return.
The DOS vector table stays inside the guest. A separate healthy test client
exercised BX=2 and the original WEP restoring vectors 34h–3Eh.

The initial stop was AD_RSRC S1:02A9, GlobalAlloc(2042h, 81). A movable,
zero-initialized, shared block needs a handle that GlobalLock can turn into
a pointer and GlobalHandle can recover from the selector. The allocator
then supported only fixed blocks. See the subsequent result above.

All 431 public tests and 17 private checks passed. The latter include
linking Clocks, Globe and Marbles with both libraries, three draws and
orderly shutdown on all 25 supported profiles, and extended checks for
five originals. The three additional link checks establish no new playback.

## December 24, 2026 - AD_RSRC reaches LoadLibrary

The ordinary gateway now answers [GetWinFlags](research/ad-rsrc-investigation.md#windows-flags-and-the-next-load-request).
The original AD_RSRC startup sees 0000:0413 in DX:AX and proceeds to
**KERNEL #95, LoadLibrary("WIN87EM")** at S1:1262. The helper still stops
before Aquatic Realm starts. Starry Night retains its tested 0412h flags.
All 427 public tests and 15 private checks passed, including the 25-profile
smoke run and 600 Starry Night draws. No new profile was promoted.

## December 24, 2026 - AD_RSRC reads BIOS time and DOS version

The [startup trace](research/ad-rsrc-investigation.md#startup-interrupts)
now passes INT 1Ah/AH=00h and INT 21h/AH=30h with ordinary session services.
The initial stop was KERNEL #132 (GetWinFlags) at AD_RSRC S1:015F, immediately
after storing the DOS version. Aquatic Realm's own startup and drawing
remain unproven on this path. Keep the prior temporary replies out of playback.

## December 24, 2026 - Static Win16 shared libraries

The [linker and session](research/ad-rsrc-investigation.md#shared-library-implementation)
now support explicitly supplied guest DLLs. A three-image fixture verified
dependency-first startup, caller-cleaned far calls, independent heaps and
reverse WEP. All four selected AD_RSRC callers linked in diagnostic mode.
In isolation, Aquatic Realm's original calls to #34 and #36 now obtain its
4,752-byte RESINFO table. A separate probe with temporary service responses
ran both original startups and reached #37.

**Initial production boundary.** The first linked run stopped at INT 1Ah
in AD_RSRC startup after LocalInit. See the subsequent interrupt work above.
No new saver was promoted.
All 25 existing profiles completed a 640×480 smoke run with three draws
and orderly shutdown. This checks execution and cleanup only.

## December 24, 2026 - Keep original Windows libraries an option

The [loader design](architecture.md#361-keep-original-win16-libraries-available-as-a-design-option)
leaves room to run selected user-supplied Win16 libraries if that reduces
the Windows behavior we need to implement. AD_RSRC remains the first target.

**Loader check only.** With the [inventoried files](research/windows98-collection-inventory.md#recovered-helper-libraries),
`NeReader` parsed WIN87EM.DLL (12,800 bytes, two segments, three KERNEL
imports). Its NE flags are 0x8300 with no automatic data segment.
`NeLoadPlan.CreateWithImportResolver` requires single-data mode and an
automatic data segment, so it rejected this image before calling the resolver.
With AD_RSRC.DLL the same probe reached the first import, KERNEL #24, where
it deliberately stopped. Neither image executed in this check. Supporting
WIN87EM would require investigating its data and startup assumptions even
before trying its exports.

## December 24, 2026 - Aquatic Realm reaches a named resource lookup

In a [diagnostic run](research/ad-rsrc-investigation.md#aquatic-realm-calls-through-a-table),
original AD_RSRC #34 installed a function table in Aquatic Realm's stack
storage. Aquatic Realm used it to call #36, absent from its imports.
The DLL requested Aquatic Realm's `RESINFO` / `resinfotable`. Our NE catalog
found 4,752 bytes. The Win16 service returned zero because it accepts only
RT_RCDATA. Next, test custom resource lifetimes by instance, type and ID.
The probe skipped DLL startup and stopped at lookup. No new saver was promoted.

## December 24, 2026 - Original After Dark playback mirrors one bitmap

The owner requested the same original on every monitor with one emulator.
Ocuvera now creates one primary scene, worker and mailbox reader. Passive
secondary windows display the same live WPF bitmap. Each display centers
the 4:3 guest image. Native scenes retain their existing policies.

All 21 Ocuvera tests passed, including rendered pixel comparisons and
awaited mirror cleanup. After backup, the System32 saver was updated and
its hash verified. The staged and installed [offscreen runs](ocuvera-integration.md#december-24-shared-display-acceptance)
both verified all 25 originals with one secondary view before and after
restart. Physical window placement and panel refresh timing remain unverified.

## December 23, 2026 - Mountains joins the published rotation

**Original execution.** [AD20 Mountains](research/mountains.md) now runs
the Earth view with complexity 3, zoom 50 and a 200,000-instruction limit
per call. The guest supplies the terrain, status message, colors and timing.
The host draws fixed lettering, reports no input and uses each DC's polygon
fill mode with the shared scanlines. Historical visual fidelity is unmeasured.

**Evidence.** At both 640×480 and 800×600 the original drew six different
settled landscapes over 3,600 calls. Two three-minute live runs each
produced 13. The standalone WPF player passed bitmap readback, restart
and shutdown. Release built cleanly. All 414 public tests, three Mountains,
13 Penrose, 20 bitmap family and 15 Ocuvera tests passed. The
[audit](milestones/milestone-1.md) checked 49 paths. The published saver
passed [offscreen rotation and restart](ocuvera-integration.md) for 25
originals, including **20 of 26** selections. Six remain.

**Installation verified December 24.** The combined update installed
to System32 at 22:19 Central on December 23 after the old saver exited.
The installed hash matches the published file. A subsequent normal session
discovered all 25 originals. Both the install-time check and the December 24
recheck passed native execution, offscreen Penrose and Mountains playback,
restart, shutdown and simulated overnight selection. No settings changed.
The actual midnight transition and physical monitor placement remain open.
The next shared
compatibility question is [AD_RSRC startup and ownership](research/after-penrose.md)
for Aquatic Realm, Clocks, Globe and Marbles.

## December 23, 2026 - Candidate probes after Penrose

[Mountains and the first Aquatic Realm calls](research/after-penrose.md)
records the isolated trials. Mountains drew in color and closed at 640×480
with a no-key reply, omitted progress text and the existing winding fill
algorithm. Aquatic Realm, Globe, Clocks and Marbles called and returned
from original AD_RSRC exports #73 and #74. Helper startup succeeded in a
separate diagnostic experiment. Aquatic Realm reached #34 after a large
allocate/free check. Combined initialization, helper ownership and aquarium
rendering remain open. No new supported identity or installation change.

## December 23, 2026 - Penrose joined the Ocuvera rotation in the published build

**Production.** The exact AD20 Penrose artifact uses Random, a host drawing
region and the original guest's tile generation. A per-profile instruction
limit replaces budgets embedded in the registry. Penrose gets eight million
visits per invocation, with unchanged budgets for all earlier originals.
The guest still checks instruction addresses, service exits and native time.
The hook now avoids taking a full register snapshot on ordinary instructions.
See [the investigation and production measurements](research/penrose-regions.md).

**Execution.** Two deterministic passes each completed 12,000 draws at
640×480 and 6,000 at 800×600. Their peaks were 2,774,263 and 4,158,900
visits, respectively. The 640×480 live worker ran seven minutes, reached
8,620 observed changes and freed 17,172 of 17,172 allocations. Stop took
85 ms in that run and about 1.2 seconds when requested inside draw 125.
Startup and later geometry can visibly pause. No historical timing or
pixel equivalence is claimed.

**Verification.** Release build clean. 405 public tests, 13 LocalPenrose,
three PenroseSoak, eight LocalFive, 20 LocalBitmapFamily and 15 Ocuvera
tests passed. The [milestone audit](milestones/milestone-1.md) checked 49
artifact paths. The x64 single-file build passed native execution, offscreen
playback, rotation, restart and shutdown for 24 originals including 19 of
26 selections. A two-original test exercised Penrose overnight with a
manager-local clock. See [the separate host proof](ocuvera-integration.md).

**Deployment boundary.** The selected System32 saver was still running.
The original file was backed up and the verified replacement queued for
normal exit. The subsequent Mountains build superseded this queue entry.
Unattended activation
of the new build, a second machine and physical monitor placement remain open.

## December 23, 2026 - Original Penrose draws color tiles

**Implemented.** GDI #63 CreatePolygonRgn now creates detached, unclipped
ALTERNATE and WINDING geometry. The observed path added GetRgnBox, LPtoDP,
OffsetRgn, RectInRegionOld, FrameRgn and Polyline. CombineRgn now intersects
or subtracts polygon bands, including aliased inputs. The software renderer
paints elliptic fills and inside frames through the current clip.
See [mechanism, limits and measurements](research/penrose-regions.md).

**Host contract.** The SDK and S2:1BA4 identify AD_MODULE+0 as hDrawRgn.
The initial 250-draw run with zero in this field never changed a pixel.
The opt-in profile now supplies a host-owned screen rectangle. At 320×240
the original code created its first offscreen polygon on draw 11 and
changed 5,352 pixels on draw 17. All five named tile styles independently
showed color and shut down successfully after 100 draws.

**Execution boundary.** Under the initial two-million-instruction ceiling
Random finished 1,200 draws at 320×240 with 498 image changes, 1,453 polygon
creations and 2,477 allocations balanced by 2,477 frees. Controlled stops
at 640×480 and 800×600 closed cleanly after 120 and 150 draws. Longer runs
stopped at draws 125 and 155 respectively. In an isolated four-million
experiment both larger sizes finished 1,200 draws and released all blocks.
At 800×600 draw 520 used 3,843,731 visits with no GDI calls. The guest's
two DS:0884 handle-search loops contributed 35.7%. The shared limits are
unchanged. Next measure live pacing and cancellation at a bounded guest size.

**Proof.** 404 public cases, 12 private Penrose cases, 8 LocalFive cases
and 20 LocalBitmapFamily cases passed. Both Release builds succeeded.
The [opt-in test instructions](testing.md#fixed-global-heap-and-optional-penrose-tests)
include local image capture. Private evidence is in `artifacts/penrose-gdi/`
including `color.log`, `long640.log`, `long800.log`, `profile.log`, `hot.txt`
and `index.html`. Ellipses and wide strokes remain approximations. No
Windows 98 visual comparison, production registration or installation.

## December 23, 2026 - Shared fixed global heap and Penrose session proof

**Implemented.** Each guest installs one GDT with space for 2,048 reusable
data selectors beyond the static segments. Each slot owns a stable 64 KiB
address range. Allocation maps only the required pages, sets a byte limit
and refreshes any cached data registers on reuse. Free clears the descriptor
and unmaps the pages. The 16 MiB mapped-page budget and selector limit are
independent host choices. KERNEL handles fixed blocks of 1–65,536 bytes.
Their handles equal their selectors. Ordinary fixed locks do not add a hold.
Explicit wires are counted separately. Host records retain their existing
lock checks. Movable blocks, compaction and GlobalReAlloc remain open.

**Boundary experiment.** With a 60-byte descriptor, Unicorn 2.1.3 allowed
a guest byte read at offset 003Ch in the mapped page. The host already
rejected that offset. Guest read/write hooks now check the requested extent.
The same read stopped at 0108:003C on allocation and after reuse. Between
free and reuse it faulted on unmapped memory. Public guest-code tests also
cover word accesses straddling the limit and reuse at a smaller size.

**Original-code evidence.** The opt-in [Penrose tests](../tests/AfterDarker.Tests/LocalPenrose/PenroseHeapTests.cs)
use AD20 SHA-256 `42C32067DA430B3D4C68B99F196267173AE9E7571A4D8400CF06A2673799093A`
in AfterDarkSession with retained x87 sites, RGB display metrics, controls
5/0/0/0 and BLANK=11. This hash uses DS:1278 for the startup instance,
01E4 for PREINITIALIZE compatibility, 1272 for the HDC and 1274/127A for
the system/module pointers. The shared heap reproduced the probe counts below.

| Guest size | Draws | Allocations | Peak live blocks | Live before shutdown | Frees after CLOSE/WEP |
| --- | ---: | ---: | ---: | ---: | ---: |
| 320×240 | 1 | 1 | 1 | 1 | 1 |
| 320×240 | 10 | 522 | 107 | 63 | 522 |
| 640×480 | 10 | 651 | 183 | 113 | 651 |
| 800×600 | 10 | 719 | 222 | 143 | 719 |

All four shutdowns left zero live blocks and locks. A separate 320×240
run stopped on draw 11 at GDI #63 CreatePolygonRgn. Next exercise the
observed five-point ALTERNATE region. Penrose remains diagnostic only.
This verifies the allocation path without a Windows 98 comparison or a
claim of visible playback. The production catalog and installation are unchanged.

**Verification.** All 381 public tests passed. The combined local run passed
394 tests including five Penrose cases and the five-original playback suite.
See [testing](testing.md) for the opt-in command. Release builds of After
Darker and Ocuvera Toasters passed. Local diagnostics are under
`artifacts/global-heap-production/`.

## December 23, 2026 - How much of the global heap should be shared?

**Artifact evidence.** A fresh NE import scan of 65 distinct local `.AD`
hashes left 43 outside the production registry. The 23 registered originals
include 22 of these files and the embedded Starry Night. Of the 43, 38 import
both GlobalAlloc and GlobalFree, 27 GlobalReAlloc, 23 GlobalHandle and 20
GlobalSize. Only Penrose imports GlobalWire and GlobalUnWire directly. Imports
can include dormant library code. These counts exclude helper DLLs.

Six of eight outstanding milestone primaries import GlobalAlloc. Four share
an allocation sequence setting GMEM_MOVEABLE and an unlock/resize/relock
sequence. The S1 GlobalReAlloc CALL offsets are 0346 (Aquatic Realm), 0334
(Clocks), 06A4 (Globe) and 0350 (Marbles). Flying Toasters Pro at S1:08DB
and eleven other files push 2042h before GlobalAlloc. These are static
observations, without evidence of live counts or reachability. Mountains and
Vertigo lack direct GlobalAlloc imports. Separately, BORIS.AD has 31 NE
segments, over the loader's current 16-segment limit before heap allocation.

**Controlled probes.** With the Penrose inputs below and a 1,200-slot
diagnostic pool, changing only guest dimensions gave the following results.
All three runs reached CreatePolygonRgn on draw 11 with unchanged pixels.

| Guest size | Allocations through draw 10 | Peak live 60-byte blocks | Live after draw 10 |
| --- | ---: | ---: | ---: |
| 320×240 | 522 | 107 | 63 |
| 640×480 | 651 | 183 | 113 |
| 800×600 | 719 | 222 | 143 |

A separate synthetic test changed the installed descriptor for 0050h from
one base to another. ES still read 1111h until a reload of that same selector
read 2222h. A private variant kept each descriptor's base and 60-byte limit
stable, mapping a page at allocation and unmapping it on free while the CPU
was stopped. At 320×240 and 640×480, recorded allocation events and phase
summaries matched the pre-mapped version through draw 10. CLOSE/WEP left
zero tracked allocations and locks. The probe retained registry entries for
reuse. Stale handles, variable limits and resizing remain untested. Neither
version implements production guest allocation. All 369 standard tests passed.

**Design recommendation.** Separate selector slots and their backing pages
from Win16 handle identity and lifetime. Reserve bounded, disjoint address
ranges at setup. Count live bytes and slots separately. Keep fixed handle
equality specific to the applicable allocation class. Test a movable resize
against a second module before generalizing the Penrose path. Private evidence
is in `artifacts/global-heap-review/` (modules.json, p-*.json, on-demand-*.json
and segment-test.log).

## December 23, 2026 - Penrose fixed blocks and first polygon request

Same AD20 hash as the December 21 experiment. The original code returns from
GlobalAlloc at S2:0056 and stores AX in a table at DS:0884. The release routine
at S2:00A4 searches that table using the selector word of the supplied far
pointer. **The fixed handle must match the pointer's selector.** In a private
probe, returning 0450h for 0050:0000 reached an error path (lstrcpy) on draw 2.
Returning 0050h allowed release. The first call requested 60 bytes with 0060h
(fixed, GMEM_NODISCARD | GMEM_ZEROINIT). GetVersion AX=0A03h led to GlobalLock,
while AX=0003h led to GlobalWire. The 0A03h run used GlobalUnWire and GlobalFree
on release. Do not assume lock/unlock symmetry.

The private probe used 320×240, controls 5/0/0/0, tick step 2500, retained x87
sites and accepted BLANK=11 on RGB24. It pre-mapped bounded zeroed slots with
one selector per block, recycled freed slots and modeled GlobalUnWire as a
release of the probe's lock. The stock 32-slot limit leaves 23 free here,
exhausted on draw 5. With 106 slots the probe stopped on draw 10. With 107
it completed ten draws (522 allocations, all 60 bytes, 459 frees, 63 live).
Stopping there gave 522 frees and zero outstanding locks after CLOSE/WEP.
Continuing instead reached GDI #63 CreatePolygonRgn on draw 11 with five
POINTs and ALTERNATE fill. No pixels had changed. This peak is specific to
the measured run. The private reports are in `artifacts/penrose-alloc/`
(`cap106`, `through10`, `through11`). All 369 standard tests passed afterward.

Next implement bounded selector allocation and reuse for fixed blocks, including
failure and early close. Keep the pool clear of the GDT and host selectors.
The diagnostic stand-ins establish neither general Win16 wire semantics nor
production playback.

## December 21, 2026 - Isolated Penrose x87 execution

The first rejected relocation in PENROSE.AD (SHA-256
`42C32067DA430B3D4C68B99F196267173AE9E7571A4D8400CF06A2673799093A`)
was a type 5 OS fixup at S2:0843, `9B DC 06 16 05` (FWAIT and FADD of 0.5).
With `retainX87` enabled for this experiment, the loader accepted all 66 sites.
After FNINIT, the original S2:0831 sequence and its S3:0200 conversion helper
returned 132, 21, 0 and -20 in DX:AX for injected words (2,3), (0,1), (0,0)
and (0,-1) at [BP+8] and [BP+6]. This matches truncating
`(a * 1.61803 + b) * 21.16026 + 0.5`. The private trace is under
`artifacts/x87-lesson/`. This proves isolated arithmetic and conversion only.
The [fuller diagnostic run](research/original-candidate-review.md) reached GlobalAlloc.

The [Windows 3.1 SDK, §13.1.2, pp. 308–309](https://bitsavers.trailing-edge.com/pdf/microsoft/windows_3.1/Microsoft_Windows_3.1_SDK_1992/PC28915-0492_Programmers_Reference_Volume_1_199204.pdf#page=327)
specifies a WIN87EM exception poll even with a coprocessor for type 6 sites.
Our host retains `90 9B` at S3:0215. Compare that pair and S2:0843 in loaded
Windows 98 memory before assuming identical exception behavior.

## December 20, 2026 - Five more originals installed in Ocuvera

The production registry now has **23 originals**. [Milestone 1](milestones/milestone-1.md)
has **18 of 26** supported and locally verified in Ocuvera. Wrap Around, Rose,
Down the Drain and Starry Night advance the milestone. Warp is a separate extra.
The [execution record](research/five-originals.md) gives hashes, controls,
observations, adaptations, and reproduction steps. The metadata audit now
reads the artifact registry and checks local verification counts and the registry digest.

The shared loader validates and retains known x87 sites on these exact paths.
Starry Night calls the original ADW30.EXE dispatcher directly, with SS sharing
DGROUP and no desktop startup or WEP. Rose reads its named tables. Down the
Drain subtracts rectangles over a generated grid. Warp receives MODULESELECTED
before PREINITIALIZE. Unknown embedded application imports trap on use.

All 369 public tests plus eight private cases passed. All 35 sampled frames
matched the diagnostic runs. Five standalone WPF readback, restart and close
checks passed. A 12,000-draw Down the Drain run still changed at every
500-draw sample. With 30 buildings, Starry Night reached its XOR path on
draw 60 and cleaned up on immediate stop. With 40 buildings and the same
clock, 600 draws never took that branch.

The selected System32 single-file Ocuvera release passed the native probe and
[23-original installed acceptance](ocuvera-integration.md#december-20-system32-acceptance).
The private reports are under ignored `artifacts/five-originals/`. The original
programs stayed in the user's collection. No VM was used. Historical comparison,
a Windows idle-trigger observation and a full rotation soak remain separate.
For the next shared-service experiment, trace Penrose's first GlobalAlloc
and its subsequent handle and lock use before implementing an allocator.

## December 19: four milestone candidates drew in isolated experiments

The [candidate review](research/original-candidate-review.md) rechecked 65
distinct standalone modules. At that point production was at **18 originals, 14 of 26
milestone selections**. All 18 completed the short baseline. The configured
Ocuvera folder yielded those same 18 identities through runtime discovery.

Wrap Around, Rose, Down the Drain and Starry Night each completed 600 diagnostic
draws at 640×480 with cleanup. Starry Night ran through the original
`ADW30.EXE` export `MODULE` at S3:F7F2 with a shared stack/data selector,
without launching the application. A second building count exposed a delayed
XOR bitmap copy. Warp also passed and remains outside the milestone.

Start with Wrap Around to test the narrow x87 loader policy, then reuse it for
Rose and Down the Drain. The experiments live under ignored artifacts. No
profile, production loader behavior, milestone count or installed saver changed.

## November 14: original Lasers played inside Ocuvera's System32 single-file saver

Ocuvera's existing x64 single-file publish profile bundled the native engine.
In a fresh extraction cache the Unicorn DLL matched our pinned binary by SHA-256.
Only `ocuvera.scr` was installed in System32. The installed process passed the
native hook/stop/resume check (AX=12), presented eight Lasers frames, rotated
to a native scene, restarted Lasers and completed CLOSE/WEP. System32 was the
working directory during playback. Windows' selected saver now points at this
copy. Those were explicit diagnostic launches; automatic selection frequency
is measured separately by Ocuvera's fullscreen journal.

## November 1: Windows screensaver selection corrected and preview verified

The legacy installer/settings dialog converted Ocuvera's installation directory
to a short alias that resolved to the settings directory on this machine. A
Windows preview still launched the old System32 executable despite the earlier
registry-only change. A complete installation at `%LOCALAPPDATA%\ADToast\adtoast.scr`
avoids generated short names and the old basename. Windows preview launched that
exact executable and logged discovery of all 18 supported originals; its native
diagnostic passed. Timeout and secure-resume settings are unchanged. The Ocuvera
publish profile now targets this location. An unattended idle launch remains
unverified; see [the observed mechanism and evidence](localappdata-publishing.md).

## October 11: AD_RSRC original-helper investigation

Static inspection of the recovered Graphics Module Library found 149 exports and
49 distinct imports. Sampled paths cover custom RESINFO resource metadata, nested
global buffers, DIB rendering, palette/DC helpers, field accessors and timing.
Startup itself attempts and frees a 35,000-byte global block, initializes palette
state and calls a tick-based calibration routine. It also requests interrupts
outside our current DOS clock subset. The helper has 93 floating-point OS fixups.

Prefer a bounded same-guest loading experiment over translating the helper's
ordinal API to C#: guest pointers and calling conventions can stay within Unicorn.
The load-plan resolver already accepts guest export addresses, but session layout,
module lifetimes, per-module heaps/resources, global allocation and reached host
services need work. See [the findings and proposed proof](research/ad-rsrc-investigation.md).
This was static analysis only; no helper startup or export executed, no production
code changed, and no module was promoted to supported.

## October 5: Marbles effort assessment

A fresh single-file probe confirms the selected original still stops in loading,
before any guest execution. Coverage is 25 implemented / 67 unimplemented distinct
imports, including 49 unresolved AD_RSRC ordinals. Static inspection narrowed the
first blocker to four zero-addend selector fixups, but also identified 964 floating-
point OS fixups, WIN87EM's register ABI, and missing global allocation. We have the
small original resource helper; sample exports include simple accessors as well as
internal helper calls. Counts alone do not establish the required visual path.
See [the bounded assessment and rough effort range](research/marbles-readiness.md).
No production code or module support changed. The recommended next checkpoint is
loader/FPU conformance followed by an initialization trace, before a broad helper port.


## October 4: original modules integrated into Ocuvera

The owner authorized consumer integration following the LocalAppData deployment
proof. One After Dark entry now discovers external files by the runtime catalog's
hashes, selects originals internally, presents copied frames, and awaits guest
shutdown through Ocuvera rotation/input/window exit. Native scenes inherit an
immediately completed StopAsync. No new Win16 API was required.

The installed `.scr` passed original -> Whitney -> original -> repeated stop for
all **18 supported artifacts**, including visible intermediate-image delivery for
Rainstorm and Zot!. Cleanup assertions found no retained locks or owned guest
resources. **357 After Darker tests and 6 Ocuvera tests passed**. This is bounded
local integration evidence, not a long soak, second-machine or physical multi-
monitor verification. See [the implementation and setup guide](ocuvera-integration.md).
Earlier deployment-only notes below describe the preceding increment.


Last updated: 2026-10-04

## Project phase

**LocalAppData publishing configured and verified (October 4).** Both executable
projects now have Release/win-x64/framework-dependent Visual Studio profiles:
AfterDarker.Wpf publishes to `%LOCALAPPDATA%\AfterDarker`, Ocuvera to
`%LOCALAPPDATA%\OcuveraToasters`. Ocuvera references Runtime/Core and receives
managed/native Unicorn dependencies. Explicit host-imported build targets apply
and verify the CFG workaround before Ocuvera copies `.exe` to `.scr`; the two
published files were byte-identical. No system policy or screensaver selection
was changed. See [the publish guide](localappdata-publishing.md).

The installed `.scr` passed source-owned 16-bit addition with hook stop/resume
from another working directory (AX=12, x64). The published WPF player passed
Spheres readback, stop/restart and clean shutdown. All **354 public tests passed**.
Shell association launching replaced diagnostic arguments with `/S`; the new
verification helper uses direct process creation. Visual Studio profile targets
were exercised by CLI, not the VS UI; the second machine remains untested.
This delivers build/publish configuration only. The actual Ocuvera After Dark
scene and awaitable rotation/exit adapter remain pending; no Win16 surface grew.

**Deployment simplified (October 4).** The owner prefers a Visual Studio folder-
publish profile targeting `%LOCALAPPDATA%\OcuveraToasters` on two owned machines,
both with Visual Studio. Complete Release output is acceptable for the first
working integration. Plan Release/win-x64/framework-dependent output with the
matching .NET Windows Desktop runtime, automatic CFG configuration and `.scr`
copy, and external AD files/settings. No installer or clean-machine deployment
proof is required. The consumer profile is now implemented as recorded above;
the scene/lifetime integration is still pending.

**Primary-monitor-only scope (September 30, superseded December 24).** The owner confirmed that original
AD screensavers will only run on the main monitor. The integration plan now
uses Ocuvera's PrimaryOnlyWithBlanking mode as the permanent playback boundary:
one guest, one worker and one mailbox consumer, with secondary displays black.
Mirrored playback, per-monitor guests, frame fan-out and cross-monitor seed
coordination are removed from the planned work. Verify primary-display placement
and secondary blanking; implementation and deployment remain pending.

**Ocuvera integration scoped, not implemented (September 29).** Fresh source
inspection found After Darker `a5683f2` and Ocuvera `db2e78e` clean on main.
The [current plan](ocuvera-integration-plan.md) uses one After Dark scene entry
that randomly selects a supported original, the existing background worker and
RGB24 frames, plus awaitable stop propagated through Ocuvera rotation/exit.
The owner explicitly welcomes small consumer-interface changes and a complete
installation folder deployed by PowerShell to a few owned machines. NuGet and
single-file bundling are optional. Existing embedded-resource loading carries
over; generalized external helper loading is not introduced by packaging.
The first unresolved proof is Unicorn/apphost behavior from a folder-published
Ocuvera-style `.scr`, followed by real rotation and shutdown. No Ocuvera source,
runtime implementation, package or installation was changed in this assessment.
The 26-selection scope below remains unchanged; this is integration planning.

**Milestone 1 is now the fixed v1 target:** [26 owner-selected screensavers](milestones/milestone-1.md),
then integration into Ocuvera Toasters. Following Spheres production verification
on September 28, there are 14 supported selections, 11 identified but
unimplemented modules, and Starry Night requiring an identity/execution
investigation. All 25 standalone primary files match the prior audit hashes;
Starry Night text is present in ADW30.EXE and ADTASK.DLL, but no standalone `.AD`
was found. Flying Toasters maps to the available Flying Toasters Pro artifact.
Naming aliases, versions and hashes are in the [milestone manifest](milestones/milestone-1.json).
There are 18 supported profiles overall; four fall outside the selected list
and remain supported. Ocuvera integration is still pending. The original scope
audit was metadata-only; Spheres now has fresh production verification below.
Additional modules are optional after v1.

**Spheres is supported (September 28).** The exact AD30 artifact now has a
hash-checked production profile with controls 55/5/100/1, square pixels and an
explicit PRIMARY_PAL-to-direct-RGB host adaptation. No new Win16 API was needed.
Original code draws one shading band per DRAWFRAME, 34 bands per sphere, clears
after 100 spheres and continues. See [the mechanism and proof boundary](research/spheres-execution.md).

- **359 tests passed**: 353 public and six opt-in Spheres cases; zero failures/skips.
- 3,401 draws / 1,126,111 instructions before shutdown, 204 brush colors; exactly
  balanced brush create/delete calls and a verified black image at draw 3,400.
- Independent guests, small/odd/maximum dimensions, artifact/option rejection,
  clean CLOSE/WEP, stack restoration and no outstanding locks/local allocations.
- WPF build had no warnings/errors; playback/readback, unsupported-file rejection,
  stop/restart, switch to Shapes and close while playing all passed.
- Captures visually show shaded overlapping spheres. Historical palette/raster
  pixel fidelity and untested settings are not claimed. Evidence stays ignored
  under `artifacts/spheres/`; the **Spheres** F5 launch profile is available.

**Production playback remains hand rolled. Puzzle is supported.** The native
Gravity/Puzzle spike was removed after the controlled comparison did not establish
a clear quicker/easier delivery path. The [decision record](research/native-gdi-spike-decision.md)
preserves code examples, measured costs, outcomes and conditions for revisiting
reuse. `AGENTS.md` points future work there before repeating the experiment.

Puzzle adds CopyRect, UnionRect and hand rolled ScrollDC around our existing
bitmap copier. Lesson 12 produces 1,800 draws and thirty animation captures;
the WPF profile is **Puzzle - hand rolled**. See [the mechanism and limits](research/puzzle-execution.md).

Post-removal verification (2026-09-21):

- **364 tests passed**, zero failures/skips: 353 public + 7 local Gravity + 4 local Puzzle.
- WPF build: zero warnings/errors.
- Fresh lesson 12: 1,800 draws, 1,639 changed frames, 388,768 instructions,
  30,183 imports and clean CLOSE/WEP. All thirty animation PNGs match the archived
  hand rolled comparison byte for byte.
- WPF Puzzle playback/readback, stop/restart, switch to Gravity and close while
  playing passed. Rainstorm's intermediate-lightning smoke also passed after
  restoring the pre-spike sequential asynchronous playback owner.
- Private evidence: `artifacts/puzzle/final-hand-rolled/report.json`,
  `artifacts/puzzle/final-wpf/report.json`, `artifacts/puzzle/final-rainstorm/report.json`.
  Inputs, captures and the private source archive remain ignored.

Native Windows calls remain only as conformance oracles for rendering. There is
no production native drawing backend, toggle, extra interface or native DC
ownership requirement. This proves the supported paths above, not historical
Windows pixel fidelity or all remaining AD modules. Wine and other reuse options
are being evaluated before more screensavers. The [original-host WineVDM trial](research/winevdm-original-host-trial.md)
reached the original ADW30 startup warning in the tool-driven trial. The owner
subsequently reported that default Starry Night runs, with difficulty discovering
other modules; this is user-observed behavior, not a new automated playback proof.

The [Wine CodeQL dependency graph](research/wine-dependency-graph-results.md)
now covers 24 selected Wine modules: 451 successful extracted compilation units,
zero extractor failures, and 125,021 call sites. The private inventory covers
65 screensaver hashes plus seven referenced helper DLLs; 360 referenced Wine
export identities comprise 354 imports mapped to function roots plus six
constant/stub identities.
The portable SQLite dataset and hashed evidence live in ignored
`artifacts/wine-analysis/`; analysis/reproduction code is in `tools/wine-analysis/`.

The graph separates named calls, structural dispatch candidates and unresolved
sites. It exposes small scaling algorithms inside much larger shared-runtime
closures and records state/pointer/handle dependencies for adaptation research.
There are 6,241 unresolved indirect sites and 218 source symbols with multiple
definitions in this unlinked-object index. Excluded backends, inactive branches,
assembly and actual playback paths remain proof gaps. This is not a whole-Wine
graph, a new supported API surface, or a suite-wide port estimate. Four Python
tests, a compiled CodeQL dispatch fixture and nine graph consistency/landmark
checks passed. Production playback remains unchanged.

The [WineVDM tracing assessment](research/winevdm-tracing-assessment.md) verifies
v0.9.0 source support for Win16 API relay calls/returns, reverse callbacks,
original-DLL snooping and module diagnostics. Recommended next evidence step:
a bounded capture of a supported calibration module and a few owner-prioritized
favorites, producing missing API/argument contracts rather than raw call counts.
No new trace was captured in this assessment. WineVDM's native Windows delegation
means these logs cannot be treated as coverage of our upstream Wine source graph.

After Darker has a C# tutorial console host with real-mode addition and
near-call experiments, plus 16-bit protected-mode far-call and synthetic host
gateway experiments using Unicorn 2.1.3. Tutorial 06 adds a narrow NE load plan
and executes the project-owned Hello42 DLL with limited startup host responses.
Tutorial 07 extends preparation to internal references, entry ordinals, and
selector/offset/far-pointer patches, with a step-by-step console walkthrough.
Tutorial 08 executes original Mondrian startup and PREINITIALIZE/INITIALIZE
with a narrowly scoped host environment. Tutorial 09 continues in that guest
through BLANK and DRAWFRAME, producing changed PNG frames on a deterministic
software surface. The WPF host now also executes Spiral Gyra through a shared
module session, adding five pen/line imports to the original nine-service slice.
Rainstorm is the third playable module, with fixed controls, shared black-pen
lookup and PtInRect support; its intermediate lightning image is now presented
with an explicit 80-ms host hold.
Fade Away is the fourth, running its original Radar effect on host-supplied
white pixels and remaining black after the fade completes.
Lasers is the fifth: its original three-ray drawing owns a movable allocation
in the new shared local heap. Tutorial 10 exposes allocation, locking, guest
writes, freeing and reuse in a small source-authored program.
Magic is the sixth: its original 100-line history and horizontal mirroring reuse
that heap and the existing pen/line APIs without new Win16 implementations.
String Theory is the seventh, with three groups of 100 strings using that same
heap and renderer. Zot! is the eighth: fixed local blocks and a clock alias
support its original lightning, with explicit intermediate presentation because
it draws and erases inside a single DRAWFRAME. These complete row 3 of the sweep.
Hard Rain is the ninth: selected stock brushes, stored pen widths and software
ellipse drawing support its original growing rings. Its profile supplies the
SDK's square-pixel aspect values. Ellipse pixels approximate modern GDI, with
a measured one-pixel neighborhood bound for the tested ring sizes.
Shapes is the tenth: owned solid brushes, null pens and filled rectangles join
the shared drawing layer. Its original code chooses random colors and shapes;
the host uses PALETTERGB's RGB values directly under an explicit adaptation.
Stained Glass is the eleventh: per-DC origins and ROP2, rectangle helpers,
explicit brush frames, SetPixel and SRCCOPY BitBlt support its original tiled
patterns at fixed color controls. Width-three strokes extend the documented
software raster approximation; scaled blits remain guarded and unexercised.
Gravity is the twelfth: off-screen bitmap ownership, temporary memory DCs,
PATCOPY and two mask blits support its original colored ball trails. The fixed
four-ball profile runs silently through an unavailable AD_SND implementation;
it still reaches sound calls even with the Sound control off.
Can of Worms, GeoBounce, Nocturnes and Punch Out brought the total to sixteen;
Puzzle now brings it to seventeen.
They add stock white-pen lookup, IsRectEmpty, Polygon, resource-backed LoadBitmap,
DC text/background attributes and copied rectangular/elliptic clip regions.
Worms and Punch Out use white input images. Tutorial 11 walks NE resource aliases
and DIB decoding into typed RGB images without constructing a guest CPU.
This remains narrow compatibility support, not general Win16 emulation.
`AfterDarker.Core` contains two extracted binary-layout helpers, a Windows NE
metadata reader, a CPU-independent load plan, and a separate After Dark
invocation-plan model. The C# MSTest project covers these mechanisms and the
eleven educational console lessons (06 needs the optional Watcom fixture;
08/09 need the analyzed local Mondrian file; 11 accepts a local NE file).

## Active scope decisions

- **Ocuvera Toasters consumption (owner decision, 2026-09-20):** the eventual
  destination is the owner's randomized WPF collection. Keep Core/Runtime
  packageable and UI-independent; Ocuvera's interfaces may evolve to accommodate
  guest lifecycle, with no-op/completed hooks for existing native scenes.
  [The assessment](ocuvera-compatibility.md) records the source comparison,
  native/CFG publication concern and proposed acceptance milestones. Integration
  is not implemented or proven yet; AGENTS.md now preserves this direction.
  The owner subsequently parked packaging/integration until the current module
  collection is rounded out. Gravity leaves the session interface unchanged and
  adds bitmap/DC ownership diagnostics to playback results.
- **Color playback across all modules (owner decision, 2026-09-20):** optional
  grayscale/monochrome paths are outside required support. If they complicate
  implementation, palette behavior, tests or UI, force the color path through
  profile controls and display capabilities and document the choice. Grayscale
  may be added by future contributors; it is not a module-completion requirement.
  Preserve guest-selected RGB values, including naturally black/white/gray content.
  This generalizes the earlier Shapes-only decision and is recorded in AGENTS.md.

## Established evidence

- **Bitmap-module family:** implemented on `codex/bitmap-module-family` from
  reviewed main `299fab6`. All four exact profiles complete 600 deterministic
  draws and CLOSE/WEP. Twenty private cases pass, covering size/seed variation,
  live clocks at 640×480, independent sessions, input rejection and cleanup.
  Actual WPF checks pass for all four in a switching cycle, including RGB
  readback, unsupported-file rejection, restart and close while playing.
  No owned pens, brushes, bitmaps, DCs, regions, local blocks or locks remain.
  Nocturnes resolves EYES through RT_NAMETABLE to bitmap #1, decodes its 102×80
  one-bit DIB and uses it as a color mask. Punch Out recycles three bitmaps and
  two regions while animating; cumulative allocations do not grow live ownership.
  Rectangle clipping/SRCPAINT and two polygon samples match modern GDI exactly.
  Elliptic clipping retains a measured software edge approximation. See the
  [execution evidence](research/bitmap-module-family.md) and
  [resource mechanism/open-source references](ne-bitmap-resources.md).
  The full regression passes **471/471** cases with Watcom and all sixteen
  modules enabled (9m 49s); the public subset contains **329** cases.

- **Gravity playback:** implemented on `codex/gravity` from reviewed main
  `67a0bf7`, after Stained Glass merged. Four balls, size 20, Clear Screen and
  Sound off execute 1,000 original drawing calls in 1,145,876 instructions
  before final blanking/cleanup. The guest builds a 60x20 bitmap, creates and
  releases a temporary memory DC on every draw, and performs 4,090 masked blits.
  The shared layer now supports four additional GDI imports, bitmap selection
  and lifetime rules, and seven named AD_SND functions with consistent failure/
  null responses. No audio resources or playback jobs are created. All seven
  private Gravity cases pass, including varied dimensions/seeds, independent
  guests, live timing and clean CLOSE/WEP. Twelve new public cases exercise the
  shared behavior; all **285 public cases** pass without proprietary input.
  The full regression passes **407/407** cases with Watcom and all twelve private
  modules enabled (7m 11s; report under `artifacts/gravity/full-regression/`).
  Actual WPF checks pass switching both ways with Stained Glass, readback,
  restart and close while playing, with no owned resources left. Native mask
  blits and PATCOPY match exact pixels for the tested cases; the reused ellipse
  raster remains an approximation. See [execution evidence, ABI details and
  sound limits](research/gravity-execution.md).

- **Stained Glass playback:** fixed Complexity/Duplication/Color controls
  `10/100/100` execute the original pattern and duplication code. Ten shared
  services add coordinate origins, binary raster mixing, rectangle helpers,
  explicit brush borders, individual pixels and overlap-safe image copies.
  Native comparisons match exact pixels for the tested one-pixel/brush/copy
  cases. Width-three lines/ellipses remain explicit approximations. Actual WPF
  checks pass switching both ways with Shapes, including readback, restart
  and close while playing. All **388 combined cases** and **273 public cases**
  pass. Seven private cases cover 2,000 draws, four further seed/size combinations,
  independent guests, dimension/artifact rejection and clean shutdown. The main
  run executes 1,164 BitBlts and 201,112 SetPixels; peak owned pens/brushes are
  one each. See [the execution and proof boundaries](research/stained-glass-execution.md).

- **Shapes playback:** fixed Color/Clear Screen First controls run 1,000 draws:
  521,164 instructions, 489 rectangles, 511 ellipses and 1,000 colors. Tests
  check each color, shape choice, bounds and random seed against the original
  algorithm. Six private cases include independent guests, dimensions and
  cleanup. Actual WPF acceptance passes alone and switching both ways with
  Hard Rain, with no owned brushes/pens, allocations or locks after shutdown.
  Native rectangle comparisons cover null and one-pixel pens; ellipses retain
  their software approximation. The owner approved direct RGB rendering in
  place of historical palette matching. All **367 combined tests** pass,
  including **259 public cases** and all ten supported modules.
  See [evidence and preview reproduction](research/shapes-execution.md).

- **Hard Rain playback:** fixed controls select five drops, size 20 and Clear
  Screen First. Original code executes 1,000 draws, 1,211 ellipses and 211
  regenerations in 308,751 instructions. Both pen widths execute, the peak is
  one created pen, and cleanup leaves no pens, allocations or locks. Six private
  cases include independent guests and dimension extremes. Actual WPF acceptance
  passes standalone and switching both ways with Rainstorm, RGB readback,
  restart and close while playing. Public cases cover pen/brush slots, Ellipse
  ABI/guards, clipping, width and arithmetic limits. Software ellipse boundaries
  are not pixel-exact native GDI; both widths have a measured one-pixel color
  neighborhood bound across radii 4–27. All **352 combined cases** pass; the
  **250 public cases** also pass separately without private files or Watcom.
  See [the evidence and limits](research/hard-rain-execution.md).

- **Rainstorm lightning presentation:** the profile now captures the original
  inverted image when USER!InvertRect returns to S2:02EB. It reuses Zot!'s
  bounded intermediate-image path and 80-ms live hold; no Win16 API or guest
  machine code changed. Tests verify exact inverted pixels at three sizes,
  unchanged completed images through two flashes, the original 300-draw
  instruction count, and cancellation during a flash followed by restoration
  and CLOSE/WEP. Actual WPF acceptance captured the intermediate image on draw
  226 with exact RGB readback, then passed restart/close and a second run
  switching to Zot! with no outstanding locks, allocations or pens.
  All **337 combined cases** passed, including the **241 public cases** and
  **nine Rainstorm cases**; no original module is needed for the public subset.
  See [the mechanism and timing boundary](research/rainstorm-execution.md).

- **Post-heap reassessment:** a fresh census confirms the same 29 artifact
  hashes; all 21 unsupported modules were probed against reviewed `2a276f0`.
  Ten pass loading and eleven stop in loader checks; none completed the probe.
  Hard Rain still requests a width-2 pen. Shapes requests RGB/GREY palettes
  before reaching its null-pen/brush/shape path. Gravity now passes the clock
  call and reaches sound, even with Sound off. Recommended next implementation
  order remains Hard Rain, Shapes, then constrained Stained Glass. A relocated
  DS prologue makes Hall of Mirrors worth a short loader investigation, while
  Wrap Around's 57 OS fixups keep it a separate floating-point proof. See the
  [updated ranking, evidence and provisional later candidates](research/module-readiness-after-heap.md).
  No production implementation or supported-module list changed.

- **String Theory and Zot! complete the heap group:** six String Theory and
  nine Zot! private cases pass, alongside all earlier tests: **333 combined
  cases** and **241 public cases**. String Theory runs 1,500 draws through its
  history/motion/color cycles; Zot! runs 30 forced strikes with 60 allocations
  and frees and 45 visible/45 erased intermediate images. Actual WPF acceptance
  passes both alone and switching both ways, with RGB readback, restart and
  close while playing. All shutdowns leave no allocations, locks or pens.
  String Theory adds no API; Zot! adds USER #15 GetCurrentTime as an alias of
  the existing tick service. Profile-owned import-return checkpoints expose
  transient images outside the native hook, with bounded, cancellable 80-ms
  live holds as a modern adaptation. See [String Theory](research/string-theory-execution.md)
  and [Zot!](research/zot-execution.md) for settings, hashes and proof limits.

- **Magic playback through shared services:** one 1,520-byte movable allocation
  holds the original line history. Six private tests pass, including 1,700 draws
  through ring, motion and color wraps, independent guests and clean shutdown.
  All **312 combined tests** and **235 public tests** pass. Actual WPF acceptance
  passed Magic alone and switching both ways with Lasers, with exact RGB
  readback, restart and close while playing; no allocations, locks or pens
  remained. Fixed controls select 100 lines, horizontal mirroring, line speed
  100 and color speed 85. No new Win16 APIs were required. See
  [Magic's evidence and proof limits](research/magic-execution.md).

- **Shared local heap and Lasers:** `Win16LocalHeap` manages fixed/movable
  allocations, zero-init, lock counts, reuse/coalescing and bounded growth in
  already-mapped guest memory. Gateway context checks caller DS explicitly.
  Original Lasers allocates 1,836 bytes beyond its initial 1-KiB reservation,
  writes ray history, draws through periodic regeneration, and frees it on
  CLOSE. No new GDI API was needed. Six private cases plus public allocator,
  ABI and tutorial cases pass; all 306 combined tests and 235 public tests pass.
  Actual standalone WPF and switching checks pass with clean shutdown. See
  [the heap guide](win16-local-heap.md) and [Lasers proof and limits](research/lasers-execution.md).
  No Windows arena reconstruction, compaction, global allocator or indexed
  palette implementation is claimed. String Theory and Zot! now reuse this heap
  as recorded above.

- **Fade Away Radar playback:** a fresh session starts white, then the original
  code erases it in coarse and fine sweeps and finishes with a black fill.
  At 640x480 the tested path completes in 3,376 draws; further draws and BLANK
  keep it black. Seven private cases cover completion at five sizes, restart,
  cleanup and artifact rejection. Six public cases cover initial RGB ownership
  and unused-import guards. All 274 tests pass with every opt-in. WPF acceptance
  passes standalone Fade Away plus switching to/from Rainstorm, readback,
  restart and close. See [execution notes](research/fade-away-execution.md).
  Radar is the only exposed effect; desktop capture is still future work.
- **Rainstorm playback:** the shared session executes startup, initialization,
  rain drawing and CLOSE/WEP for the verified artifact. Nineteen public cases
  add signed rectangle/POINT and stock-pen coverage; five private cases include
  300 draws, deterministic independent guests and dimension extremes. All 261
  tests pass with every opt-in enabled. Actual WPF acceptance verifies RGB
  readback, restart, switching to/from Spiral Gyra and close during playback.
  Final locks/pens are zero. See [execution notes](research/rainstorm-execution.md).
  The original lightning path inverts twice inside one DRAWFRAME; that initial
  increment omitted the intermediate image. The follow-up above presents it
  with an explicit modern timing policy.
- **Whole-folder readiness sweep:** all 29 local module hashes match the prior
  census. Eighteen pass the current load plan with guarded unknown import slots;
  eleven stop in the loader. Research-only adapters let Rainstorm produce
  changed pixels through ten draws and CLOSE/WEP. Four Fade Away styles change
  a synthetic starting image and complete shutdown. Lasers, Magic, String Theory
  and timed Zot! execution expose a shared local-heap requirement. See the
  [ranked report and all first blockers](research/module-readiness-sweep.md).
  These probes do not expand the WPF supported-module list or establish visual
  fidelity, endurance, exact default settings or all-mode compatibility.
- **Readable runtime boundaries:** startup register conventions, imported-call
  stack management, typed ABI conversion, service dispatch, caller-code emission
  and DOS interrupts now have purpose-named classes. Module profiles and host
  contracts have separate files; GDI context state and line stepping are also
  isolated. The [runtime code map](runtime-code-map.md) gives direct navigation
  and a worked stack example. XML comments accompany the new boundaries and
  library builds emit IntelliSense documentation. No new Windows APIs or SDK
  allocation changes are introduced.
- **Windows SDK recovered:** the original Windows 3.0 SDK header and Windows
  2.0 programmer manual establish shared `AD_SYSTEM` / `AD_MODULE` layouts,
  including four module-interpreted control values. Control resource layouts
  are also documented. See [sources and layout findings](research/after-dark-sdk.md).
  Downloads remain ignored local references. The extra system words at 0x2C
  and 0x34 remain unexplained by the public header; runtime behavior is unchanged.
- **Spiral Gyra now runs in WPF alongside Mondrian.** File > Load AD file…
  identifies supported versions by content hash, starts playback, and switches
  modules after orderly shutdown. An unsupported selection leaves the active
  guest intact. The owner has also confirmed the earlier Mondrian window works.
- The shared `AfterDarkSession<TState>` owns loading/execution/lifecycle; profiles
  hold artifact-specific records and typed checks. Host slots follow the actual
  segment count, avoiding collision with Spiral's sixth segment. The original
  Mondrian facade and all educational lesson tests remain functional.
- Five new shared GDI services implement solid pens, selection/deletion, current
  position and lines. Public tests verify real guest ABI round trips, bounded
  reusable handles, and 1,500 raster cases against Windows GDI. Seven private
  Spiral cases verify all exposed speeds, repeatability, 100 draws and cleanup.
- Actual WPF acceptance passed original-code presentation, exact pixel readback,
  unsupported-file rejection while playing, Stop/restart, both directions of
  module switching, and window close during playback. All completed guests
  returned through CLOSE/WEP with zero locks/pens. Spiral peaked at two pens.
  See [the execution notes](research/spiral-gyra-execution.md) for the hash,
  observed paths, fixed controls, budgets and palette/fidelity limitations.


- The live WPF player now executes the analyzed original Mondrian continuously
  with elapsed-time pacing, bounded diagnostics and latest-frame presentation.
  The actual-window acceptance run read back exact published RGB bytes after
  30 presentations, stopped, restarted, presented again and closed while playing.
  Both sessions returned from original CLOSE and WEP (AX=1), restored SP=1000
  and caller DS=0048, and ended with zero global locks before engine disposal.
  This is bounded runtime evidence, not indefinite endurance or historical fidelity.
- Step 5 adds explicit, idempotent Shutdown on healthy Ready sessions. Faults
  prohibit more guest calls; Dispose still releases the engine without executing
  guest code. CLOSE's 208-service budget accommodates 200 rectangle inversions,
  blanking and locks; other calls retain 128. Tests cover empty/30/300-draw
  shutdown, both clearing settings, failure within CLOSE, and restart/cancellation.
  CLOSE leaves the rectangle count unchanged; optional clear followed by XOR
  replay explains why shutdown need not leave a black image. No new Win16 API
  is added. Tutorial captures retain their existing deterministic outputs.

- WPF step 4 adds the F5-runnable live window, serialized background playback,
  a single pending-frame mailbox and dispatcher-owned WriteableBitmap. Actual
  WPF acceptance presented 30 images, verified exact bitmap RGB readback and
  nonblank original-code output, stopped and released the guest with zero locks.
  Two public tests cover mailbox coalescing, ownership and concurrent coherence.
  Step 4 still stops without original CLOSE/WEP; step 5 adds that lifecycle.


- WPF step 2 bounds default history to 256 import calls, phases and interrupts
  per kind; lifetime totals and fixed-key import counts remain complete. Full
  recording is explicit in bounded tutorials. Pixel copying into caller-owned
  storage allocates no new frame arrays; tutorial 09 swaps two reusable buffers
  and lends a read-only span to the PNG sink. A 5,000-draw run at 64x48 retains
  the fixed history size, balances global locks and uses one host pixel buffer.
  Retention capacities 0/1/8 preserve full-recording guest state, pixels and totals.
  All 30 default PNGs and report contents match the prior committed step exactly.

- Step 1 of the WPF plan introduces `AfterDarker.Runtime.MondrianSession`:
  explicit load, Initialize, Blank, DrawFrame, snapshots and idempotent Dispose.
  Both console lessons use it; a future window can reference the library without
  depending on the tutorial executable. Eight new private-module cases verify
  lifecycle order, persistent/independent guests, detached snapshots, disposal
  and faulted-session rejection. Original frame output remains unchanged.

- [Tutorial 09](tutorial-09-mondrian-frames.md) executed original Mondrian BLANK
  and 30 DRAWFRAME calls, producing 30 distinct 640x480 PNGs in 11,859 total
  instructions. Its four new imports are SetRect, GetStockObject (black brush),
  FillRect, and InvertRect. All nine imports predicted for the successful path
  were reached. Two independent runs produced identical frame hashes/state;
  all return frames and global locks balanced. A 180-image test also reached
  original rectangle removal and exceeded 50,000 lifetime instructions.
  PNGs passed independent CRC/zlib and Pillow checks and visual inspection.
  Negative rectangle extents match measured modern Windows PatBlt behavior;
  this is not Windows 3.1 pixel-fidelity proof. That bounded tutorial does not invoke CLOSE/WEP; the live host now does.

- The shared [Win16Api](../src/AfterDarker.Core/Win16/Win16Api.cs) now contains
  the named Windows implementation methods used by lessons 06, 08 and 09.
  Per-guest state lives in `Win16ApiState`; import metadata/ABI conversion lives
  in static `Win16Imports`. The implementations have no tutorial, NE loader,
  or emulator dependency. Three additional direct API cases cover independent
  guest state, configured heap failure, and environment pointer/content checks.
- [Tutorial 08](tutorial-08-mondrian-initialize.md) executes the original Mondrian
  DLL startup (AX=1), PREINITIALIZE (compatibility flag=1), and INITIALIZE.
  Eleven imported service calls and three DOS interrupts complete; real guest
  pointer dereferences read the host system/module records. Every phase returns
  with restored caller DS and balanced SS:SP/BP, and releases its global locks.
  All five supported speeds produce the expected guest-selected thresholds.
  Public synthetic tests cover import argument/return frames, guest dereferences,
  and the protected-mode INT boundary; optional private tests cover original
  initialization. LocalInit remains a checked reservation model, not a Windows
  allocator. Drawing imports stop by name; no BLANK/DRAWFRAME/CLOSE is invoked.
- Loader readability pass: `NeFormat` names the relocation tags, flags, and
  chain markers; `NeLoadPlan` distinguishes x86 sizes from host layout choices.
  Its explicit field-writing switch and comments explain destination lookup,
  chain preservation, and patching copied code/data rather than NE tables.
  Tutorial 07 uses the same names. Behavior remains unchanged; all 129
  Watcom-enabled tests pass, including the existing DLL execution checks.
- [Tutorial 07](tutorial-07-relocations.md) prepares the local Mondrian image:
  five segments, 27 internal + 17 imported relocation records, 66 chained
  relocation writes, and three export-prologue patches. Independent raw-NE
  inspection agrees with all 66 destination fields and replacement values.
  A built-in original metadata example demonstrates the same algorithm without
  private files. Import addresses are explicitly non-callable placeholders;
  no AD code or API executes. Source files remain read-only.
- [Tutorial 06](tutorial-06-load-library.md) copies the compiled DLL's segments,
  assigns descriptors, patches imported far pointers and shared-data export
  prologues, then runs real guest far calls. Observed startup AX=1, HELLOWORLD
  AX=42 and a guest store of 42, then WEP(1) AX=1; SP returns to 1000 each time.
  HELLOWORLD establishes DLL DS=0010 and restores caller DS=0030. LocalInit
  is a checked test double, GetVersion is fixed, and MessageBox fails by name.
  This is fixture execution, not an After Dark or Windows heap implementation.
- The [Hello42 fixture](../tests/fixtures/win16/hello42/README.md) builds with
  pinned Watcom into a 1,034-byte Windows NE DLL with header startup,
  `HELLOWORLD` (returns 42 in source/compiled instructions), and resident `WEP`.
  Three opt-in metadata tests and nine execution/lesson tests pass. The DLL
  imports KERNEL GetVersion/LocalInit and USER MessageBox from its runtime.
  Windows 95 execution and general Win16 compatibility remain unproven.
- [Tutorial 05](tutorials.md#tutorial-05-read-a-windows-ne-file) reads a local
  Windows NE file into typed C# records, reports startup/export addresses,
  import identities/fixup heads, resource identifiers/ranges, and an externally
  defined After Dark call plan. All 29 local NE inputs inspect successfully.
  This does not load segments, apply fixups, decode resources, or execute them.
- The [Mondrian code-path analysis](research/mondrian-static-analysis.md)
  follows startup and lifecycle branches beyond the import census. Its
  successful visuals path appears to need nine Windows imports plus DOS
  date/time services (`INT 21h`, AH=2Ah/2Ch). No files, threads, task waits,
  dialogs, or callbacks were found on that path. Clock seeding, tick-based
  pacing, two host memory records, and static rectangle history are identified.
  Tutorials 08 and 09 verify initialization and bounded drawing by execution;
  shutdown is now also verified by the live-host and session tests.
- The [C# test suite](testing.md) has 181 default passing cases: 124 unit, 46
  engine/raster conformance, and 11 tutorial checks. Twelve optional Watcom
  cases, 34 local Mondrian cases, and seven local Spiral Gyra cases bring the
  combined total to 234.
  Public tests use generated NE
  fixtures and the same guest
  programs as the lessons, with typed observations and independent assertions.
  Temporary omitted-cleanup and wrong-return mutations were rejected. This
  coverage does not extend to unimplemented Windows APIs or segment protection.
- A static [import census](research/ad-import-census.md) covers all 29 local
  Windows NE modules: 51 GDI, 35 USER, and 43 KERNEL targets (including one
  imported constant), plus 59 AD_RSRC, 10 AD_SND, and one WIN87EM target.
  No direct thread/synchronization or Win16 task-wait/yield imports were found.
  Memory management, files/settings, clocks, dialog callbacks, helper libraries,
  and GraphStat's `WinExec` import are visible. Helper DLLs were absent from that
  original input folder; the subsequent [Windows 98 extraction](research/windows98-collection-inventory.md)
  recovered all three and records their direct imports. Their execution remains
  unproven. This is artifact evidence,
  not proof of which APIs run during drawing. Per-input hashes and the full
  API-to-module mapping accompany the report.
- Tutorial 01 runs `MOV AX, 7; ADD AX, 5` in Unicorn from a native Windows C#
  host, reads `AX=12` and `IP=0x1006`, and exits successfully. This is a bounded
  two-instruction real-mode probe, not protected-mode conformance.
- Tutorial 02 maps a separate guest stack, runs a near `CALL`/`RET`, and verifies
  `AX=12`, in-call `SP=0x8FFE`, restored `SP=0x9000`, a saved return word of
  `0x1006`, final `CS:IP=0000:100E`, and unchanged `SS=0`. The program exits with
  code 0. This is observed real-mode behavior only.
- Tutorial 03 observes a same-privilege protected-mode far call between code
  descriptors with distinct nonzero bases. The callee captures `CS=0010` and
  `SP=0FFC`, adds five, and executes `RETF`. The caller stores `12` at
  `DS:0020` (linear `0x30020`). The saved return is `0008:0008`, final execution
  is `0008:000B`, and `SP=1000` is restored. `CR0.PE=1` is verified.
- Tutorial 04 observes two protected-mode far calls to synthetic gateway
  `0010:0200`. The code hook reports linear `0x20200` and stops before the
  gateway instruction executes. After `EmuStart` returns, C# reads signed
  Pascal arguments `(7, 5)` and `(-7, 5)` from `SS:0FF8`, invokes a typed
  handler, writes AX, and simulates same-privilege `RETF 4`. The resumed guest
  stores `12` and `-2` at `0018:0020` and `0018:0022`. Final `CS:IP=0008:001C`,
  restored `SP=1000`, preserved DS/SS, and `CR0.PE=1` are verified.

- Installed After Dark Windows modules can be 16-bit New Executable (`NE`)
  libraries with `MZ` containers, segment tables, imports, exports, resources,
  and relocation records.
- `.A$` files in After Dark distributions can be installer-compressed payloads
  rather than executable modules. The installed `.AD` artifact is the useful
  execution and reverse-engineering input.
- The recovered After Dark 2.0 SDK exposes a far Pascal module dispatcher:

  ```c
  int FAR PASCAL Module(int iMessage, HDC hDrawDC, HANDLE hADSystem);
  ```

- The host supplies the HDC and guest structures, and the module performs its
  drawing through imported Win16 GDI operations.
- Spiral Gyra is now the second executable target; its observed pen/line
  vocabulary is implemented and tested. Stained Glass remains a later target.
- Stained Glass is a larger 25,008-byte NE module with nine segments and imports
  from `KERNEL`, `GDI`, and `USER`. It is a useful second-stage target because it
  exercises broader drawing and object behavior and exposes rapid synchronous
  construction.
- WineVDM/OTVDM is existing evidence that Win16 applications can execute on
  modern 64-bit Windows without booting a complete Windows guest.
- Tutorial 04 demonstrates the synthetic gateway execution boundary. Tutorial
  06 now maps the fixture's real imported far pointers onto that mechanism.

## Important unproven assumptions

- Tutorials 03 and 04 are narrow protected-mode successes, not completion of
  the CPU conformance ladder. Segment-limit/access enforcement, segment
  overrides, privilege transitions, general pointer translation, and broader
  ABI layouts remain unproven. Two successful host exits/resumes do not establish
  compatibility with arbitrary Win16 guest code.
- Supported application playback is limited to the analyzed Mondrian, Spiral
  Gyra, Rainstorm, Fade Away, Lasers, Magic, String Theory, Zot!, Hard Rain and Shapes artifacts, with Radar as the only
  Fade Away style, Lasers fixed to three rays and Magic fixed to 100 lines with
  horizontal mirroring. String Theory uses three groups of 100 strings; Zot!
  uses Few Forks and Stormy frequency, with explicitly adapted flash timing.
  Hard Rain uses five drops, size 20 and square pixels; its software ellipse
  edges have a documented approximation relative to modern GDI.
  Shapes enables Color/Clear Screen First and renders PALETTERGB directly as
  RGB. Its arbitrary ellipse proportions retain the software approximation.
  Shapes requires dimensions of at least 5x5.
  Lasers requires dimensions of at least 141x141; Magic and String Theory
  require at least 3x3 to avoid zero divisors in coordinate calculations.
  The whole-folder research probes supply narrower
  observations for other modules without making them supported application
  playback. Other revisions and historical visual/pacing fidelity remain unproven.
- Production profiles supply the observed fields for their supported paths.
  The public SDK system/module structure layouts have since been recovered;
  the extra observed system words and complete cross-version behavior remain
  unresolved. Research probes use the public module-record size.
- The drawing subset includes black rectangle fill/inversion, solid cosmetic
  lines, selected stock brushes and solid ellipses with widths one/two. Other
  object types, owned brushes, wide lines, palettes, text, mapping modes and resource
  rendering remain unproven.
- The permanent engine strategy—WineVDM sidecar, custom in-process runtime, or a
  staged combination—has not been selected.

## Fidelity boundary

Prior native recreations of Rose, Spiral Gyra, and Stained Glass are valuable
algorithmic and visual references, but they are not original-code execution.
They should be treated as potential conformance oracles, not as proof that this
runtime works.

Original reference modules and media remain bring-your-own local artifacts and
must not be committed unless their redistribution status is established
explicitly.

## Next planning point

The owner has paused module expansion to evaluate reuse of existing Win16/GDI
implementations. The [reuse assessment](research/win16-reuse-assessment.md)
compares native Windows GDI, Win3mu, WineVDM, Wine, ReactOS and original helper
DLLs. Its native-GDI experiment has now been completed and retired; see
[the decision](research/native-gdi-spike-decision.md). Reassess Wine and other
faster options with the owner before implementing more modules.
The candidate ranking below remains evidence for resuming module work.

String Theory/Zot! completed row 3 of the [sweep](research/module-readiness-sweep.md).
The recommended Hard Rain, Shapes, Stained Glass and Gravity work is now done,
and the four remaining bitmap-family candidates have executable profiles.
The owner then supplied an [additional Windows 98 collection](research/windows98-collection-inventory.md):
36 additional NE modules plus the previously missing helper DLLs. The
[completed readiness audit](research/windows98-readiness-audit.md) finds two
inexpensive candidates: Spheres and Warp each draw 600 times and shut down
through existing Win16 services under explicit diagnostic host choices. Spheres
needs a PRIMARY_PAL policy; Warp needs MODULESELECTED and constrained controls.
Neither is registered in the player yet. They remain candidates after the reuse
discussion; Puzzle is now supported through the hand rolled scrolling path. The original thirteen
unsupported modules remain candidates as well.
Proprietary AD_RSRC contracts, WIN87EM/OS fixups and
general global allocations remain distinct areas; a DIB decoder does not solve
all three. The [earlier ranking](research/module-readiness-after-heap.md) is
historical. Packaging into [Ocuvera](ocuvera-compatibility.md) remains parked
until the owner is ready to resume integration.
The heap guide and Tutorial 10 retain the focused allocation lesson; Zot!'s and
Rainstorm's notes explain presentation inside an active call. Other Fade Away
styles and historical pixel/timing comparisons remain explicit limitations.

The project keeps one F5-able console app, with separate tutorial classes
invoked through `ITutorial`, alongside the live WPF host. Future expansion
remains module-driven and educational; settings dialogs, general Windows APIs
and additional modules are outside this completed step.
Issue #1 tracks the broader protected-mode and host-gateway experiments.
Tutorial 04 implements the narrow host trap; the broader issue is not complete.
See [the tutorial guide](tutorials.md).

## Session log

### 2026-09-21 - reassess Win16/GDI implementation reuse

- Inspected Win3mu's C# bridge and WineVDM's GDI forwarding, handle conversion,
  palette behavior and x86 build dependencies, plus Wine/ReactOS context.
  Recorded primary sources, source revisions, integration costs and licenses in
  the [assessment](research/win16-reuse-assessment.md).
- The existing test-only WindowsDrawingOracle already renders to a native
  memory DC/DIB and copies pixels. Re-ran its three associated raster test
  classes: 13 passed, zero failed/skipped. This is not a production backend.
- Reuse cannot remove the observed loader barriers: 32 of the 36 additional
  modules stop before execution. Recommended shared capability work alongside
  per-module regression evidence, rather than predicting full compatibility.
- No runtime behavior, dependency, supported profile or public contract changed.
  No external project was compiled; Windows 98 system DLLs were not examined.
  Ocuvera's copied-frame/worker ownership requirements remain the design boundary.

### 2026-09-20 - audit all 65 extracted modules against current services

- Added an opt-in C# research probe and Python process watchdog; no production
  loader, API, renderer or supported-module identity was changed. The probe uses
  the real registry, including named sound services, and stops on unknown calls.
- All 16 recognized hashes complete 30 draws and shutdown through production
  profiles. Of the 36 additional modules, 32 stop in loading, Puzzle reaches
  DRAWFRAME/UnionRect, Satori reaches INITIALIZE/CreatePalette, Spheres reaches
  its PRIMARY_PAL host request, and Warp completes the short baseline.
- Extended Spheres through 600 color draws using a direct-RGB primary-palette
  policy. Extended Warp through 600 color draws after sending MODULESELECTED
  and choosing 30 small stars. Both clean up all tracked objects and locks;
  Warp's larger mixed-star configuration instead exceeds the CLOSE service
  budget and is recorded as a failed attempt.
- The [audit and per-file JSON](research/windows98-readiness-audit.md) record
  hashes, every first failure, configuration choices and proof limits. The 329
  default public tests pass; captures and full diagnostics remain ignored.
- Twelve new AD3 modules share ADXPL300/ADTOOL. The recovered helper code is
  available for future analysis, but recursive helper execution is not present.

### 2026-09-20 - preserve the Windows 98 file-transfer procedure

- Added a [VirtualBox file-transfer guide](virtualbox-file-transfer.md), linked
  from README and AGENTS, for extracting local inputs with host-side 7-Zip.
- Read-only inspection found the `windows98` VM running with a directly attached
  VDI and no snapshots. VirtualBox and 7-Zip are installed. The guide requires
  fresh state checks and normal guest shutdown before extraction.
- After the owner identified guest `C:\AFTERDRK` and the VM was verified powered
  off, extracted that directory plus AD_RSRC/WIN87EM from Windows directories.
  The [collection inventory](research/windows98-collection-inventory.md) records
  175 files, 65 NE modules (29 existing hashes and 36 additional modules), and
  the recovered helpers' direct imports. Everything stays in ignored local
  input/artifact folders. New playback compatibility remains to be assessed.
- The owner ran both v2 and v3 installers in that guest and requests preserving
  older and updated binaries if versions conflict. Separate collection paths
  and hash inventories preserve the inputs; all 29 extracted AD20 module hashes
  match the prior collection. This does not establish unchanged helper versions
  or recover any files already overwritten inside the guest.

### 2026-09-20 - four bitmap modules and a resource walkthrough

- Created `codex/bitmap-module-family` from reviewed main `299fab6`; implemented
  Can of Worms, GeoBounce, Nocturnes and Punch Out without requiring owner input.
- White starting images support the requested Worms behavior and Punch Out's
  desktop-image effect. All four run original code with fixed color controls
  and the existing explicit unavailable-sound contract.
- Added nine shared import implementations, WHITE_PEN, Polygon, SRCPAINT,
  copied device-coordinate regions, DC colors and bounded resource loading.
  Nocturnes requires RT_NAMETABLE alias resolution before decoding bitmap #1.
  Wine supplied useful prior art; no external code or dependency was vendored.
- Tutorial 11 follows the same resource catalog/decoder without a CPU, returning
  typed bitmap records and writing local PNGs. Its guide explains both byte
  layouts and the separation from proprietary AD_RSRC helper APIs.
- All 20 new private cases and the 471-case complete regression pass; four WPF
  runs cover every new module plus switching, restart, readback and clean close.
  Reports/captures remain under ignored `artifacts/bitmap-family/`.
- Core/Runtime remain UI-independent. The scene interface and frame transport
  are unchanged; region counts are additive diagnostics. Ocuvera integration
  remains parked. No proprietary file was added to Git.

### 2026-09-20 - Stained Glass and shared GDI state/copying

- Created `codex/stained-glass` from reviewed, clean main `a7e50ff`. The Ocuvera
  assessment is merged; implementation here stays focused on the next module.
- Original DLL startup and lifecycle use the existing loader and session.
  Artifact-specific code is confined to the typed profile/state and support
  registry. The profile uses color, controls 10/100/100, and dimensions 64–2048.
- Shared services add window origins, all 16 ROP2 modes, rectangle helpers,
  SetPixel, FrameRect and SRCCOPY BitBlt. White/hollow brushes, explicit-brush
  fills and width-three pen strokes extend existing object ownership/rendering.
- Native comparison exposed FrameRect's nonempty degenerate edge strips;
  alias-safe rectangle writes and overlap-safe copies have direct tests.
  Void Win16 rectangle helpers retain their own ABI instead of using Win32 BOOL.
- Three-pixel line and ellipse boundaries approximate modern GDI; finite native
  comparison bounds and unimplemented StretchBlt are documented explicitly.
  No new dependencies, packaging, host UI abstractions or proprietary files added.
- WPF acceptance passed switching both directions with Shapes, exact bitmap
  readback, restart and CLOSE/WEP with zero owned objects/locks/allocations.
  Local PNGs, disassembly and reports remain under ignored artifacts.
- Validation: **273/273 public cases** pass independently and **388/388 combined
  cases** pass with the compiler and all eleven modules (7m32s). The 2,000-draw
  run executes 11,212,972 instructions before shutdown; its largest draw takes
  62,089 instructions and 2,073 imports. WPF builds with zero warnings/errors.
- Changes remain uncommitted for review; no next module has been started.

### 2026-09-20 - Ocuvera package compatibility assessment

- Inspected After Darker at `ddd273c` and Ocuvera Toasters at `db2e78e`, both
  initially clean on main. Created `codex/ocuvera-compatibility-notes` here at
  the owner's request. Ocuvera remains unchanged.
- Recorded the intended package/adapter boundary and source evidence in
  [ocuvera-compatibility.md](ocuvera-compatibility.md); added durable AGENTS.md
  guidance and an architecture cross-reference. The owner explicitly permits
  coordinated interface changes in both projects, including no-op lifecycle
  hooks for existing native scenes.
- Existing module/scene and RGB bitmap boundaries align. Remaining work includes
  portable native packaging, explicit CFG/apphost handling for the final `.scr`,
  awaitable rotation/exit, typed module discovery, and monitor/timing policy.
- Verification was source inspection and documentation checks only. No package,
  Ocuvera playback, new runtime tests, deployment or license choice was performed.

### 2026-09-20 - Shapes and owned solid brushes

- Created `codex/shapes` from clean main `31042b2`. The owner authorized direct
  RGB treatment of PALETTERGB and requested rendered output for mobile review.
- Added bounded brush ownership, null-pen selection and rectangle rendering to
  the shared GDI layer. Shutdown and WPF diagnostics now include brushes.
  Existing pen/brush slots and the far-call gateway remain shared.
- The original code itself computes grayscale when Color is off (static finding).
  The enabled profile keeps Color and Clear Screen First on. A 5x5 minimum
  avoids the original uninitialized-coordinate path and possible zero divisors.
- The owner explicitly chose color-only Shapes support. Grayscale is deliberately
  out of scope and may be added by a future contributor; it is not a completion
  requirement or planned follow-up for this module.
- Six private cases pass; the 1,000-draw run checks all original random decisions
  and keeps only one temporary brush alive at a time. WPF standalone and both
  switch directions with Hard Rain pass, including restart, close and cleanup.
- Full regression passes 367 cases, including 259 public cases, the compiled
  Win16 fixture and all ten supported module profiles. Existing rectangle
  inversion and outlined ellipse comparisons remain in the regression.
- Captured 120 consecutive guest updates as exact PNGs. A six-second GIF at
  20 updates/second slows the live 60-Hz policy for mobile inspection. Decoded
  GIF colors were checked against the PNGs. Artifacts stay ignored.
- Native comparisons established Rectangle's extra right/bottom contraction
  with NULL_PEN and its empty 1x1 outlined case. Shapes' arbitrary ellipses
  retain the existing software approximation; historical palette matching is
  intentionally deferred. No heap or loader changes were needed.

### 2026-09-20 - Hard Rain and selected pen/brush geometry

- Created `codex/hard-rain` from clean reviewed main `05a435f`, after Rainstorm's
  lightning fix merged. The supported hash and fixed controls are recorded in
  [Hard Rain's guide](research/hard-rain-execution.md).
- Added independent brush selection and a pen record retaining width. Ellipse
  now uses both selected objects; CreatePen permits width two, while LineTo
  still rejects that unimplemented width before changing state. The guest's
  static 18-byte drop records are decoded into typed snapshots; no new heap is
  needed. Default instruction/service limits suffice.
- The first playback attempt exposed a guest divide-by-zero in its integer
  radius helper. SDK `ptAspect` fields had been zero because earlier modules
  did not need them. Named the offsets and supplied 1:1 in Hard Rain's profile.
- Software ellipse stepping adapts the MIT-licensed Zingl algorithm with its
  notice included. Width two uses expanded/contracted ellipse spans. Native
  comparison found 990 differing pixels at width one and 3,178 at width two
  across radii 4–27, all within one pixel of matching colors in both directions.
  This is a recorded approximation, not pixel-exact GDI or historical fidelity.
- Six private cases pass, including 1,000 draws with every radius/index checked:
  308,751 instructions, 211 regenerations, 1,211 ellipses, peak one owned pen.
  Both widths execute; all handles and locks balance at CLOSE/WEP.
- All 352 combined cases pass, including all nine supported module profiles and
  compiler-built fixture. The default suite separately passes all 250 public
  cases. Hard Rain's six cases also pass after the final profile cleanup and
  stronger per-draw pen-width/color assertions.
- Actual WPF acceptance passes standalone and switching both ways with Rainstorm,
  including RGB readback, rejection of unsupported content without stopping,
  restart and close during playback. Captures/reports remain ignored under
  `artifacts/wpf-smoke/hard-rain*` and `artifacts/wpf-smoke/rainstorm-to-hard-rain`.
- Code and documentation remain uncommitted for review. Shapes has not started.

### 2026-09-20 - present Rainstorm's original lightning image

- Created `codex/rainstorm-lightning` from reviewed main `732b1f8` (PR #19).
  The profile now captures the first InvertRect's return at NE S2:02EB, USER
  ordinal 82. The second inversion and subsequent rain updates complete
  normally. No new Win16 behavior, machine-code patch or budget increase.
- Reused the shared 80-ms cancellable live hold. The duration is a modern
  adaptation, not measured period-hardware timing. Added `FrameInfo.IsIntermediate`
  so pixels and their provenance cross the mailbox together; existing ownership
  and concurrent-transfer tests now check that metadata too.
- Expanded Rainstorm from five to nine private cases. Tests verify the exact
  inverse on draw 226 at 1x1, 321x239 and 2048x2048; two independent guests match
  through 452 draws/two flashes. The original 300-draw instruction total remains
  5,255,349. Cancellation during a published flash still runs the second inversion,
  publishes the restored image and completes CLOSE/WEP with balanced resources.
- All **337 cases** passed with Watcom and all eight module opt-ins enabled,
  including the 241 public cases. The TRX report remains ignored under
  `artifacts/rainstorm/lightning-all-tests.trx`.
- Added `--smoke-intermediate` to actual WPF acceptance. Rainstorm alone and
  Rainstorm-to-Zot! both captured a marked intermediate image on draw 226 with
  exact bitmap RGB readback, then passed Stop, restart and close while playing.
  Captures were inspected; reports and PNGs remain ignored under
  `artifacts/wpf-smoke/rainstorm-lightning*`. A stalled UI can still miss a flash
  under the bounded latest-frame policy; no historical fidelity claim is made.
- Implementation, tests and documentation remain uncommitted for review.
  The next module has not been started.

### 2026-09-19 - reassess after eight supported modules

- Created `codex/module-reassessment` from reviewed main `2a276f0`, after PR #18.
  Refreshed all 29 artifact/import records and bounded execution for the 21
  unsupported modules using current production services. All hashes match;
  ten load, eleven stop in loader checks, and every probe ends at a named blocker.
- Confirmed Hard Rain's width-2 pen even with minimum controls; identified
  Shapes' RGB_PAL/GREY_PAL replies before its null-pen failure; confirmed Gravity
  calls sound helpers with Sound off and proceeds to resource loading after a
  research-only failed open. Stained Glass still first needs a solid brush.
- Static inspection shows selected-brush/ellipse work in Hard Rain, dynamic
  brushes/ellipse/rectangle work in Shapes, and broader GDI state/blits in
  Stained Glass. Hall of Mirrors already has a selector-relocated MOV AX prologue;
  the loader's separate export check rejects it. No loader change was made.
- Added a new ranking and machine-readable evidence, keeping the original
  sweep intact. Source/detailed traces remain ignored. Removed the temporary
  local probe test source; the unchanged default suite passes all 241 cases.
  No production code, private artifact, supported-module entry or API was added.

### 2026-09-19 - String Theory and Zot! complete the heap group

- Created `codex/string-theory-zot` from reviewed main `082ebcc`. Added two
  hash-specific profiles, typed state observations, a shared SDK-record builder,
  WPF selection and opt-in integration tests. Proprietary inputs/captures remain ignored.
- String Theory requests 4,560 movable, zeroed bytes for three groups of history.
  Controls `2/60/96/1` select three groups, 100 strings, a 21-update color cycle
  step and initial clearing. No Win16 API implementation changed for this module.
  Its 1,500-draw run observes 2,208,250 instructions and 9,000 LineTo calls.
- Zot! controls `33/0/100/0` select Few Forks/Stormy. USER #15 aliases the shared
  DWORD tick clock. Its strict deadline gate, two fixed allocations (800/1,600
  bytes) and same-call frees are checked with original import traces. No timer
  or threading service is required on this path.
- Zot! draws white/gray bolts, delays and erases black before returning. Added
  generic bounded import-return image checkpoints, configured only by Zot!'s
  profile, plus a short cancellable WPF hold. Guest code and CPU delays still
  execute. Callback reentry is rejected; Stop finishes the active call before
  CLOSE/WEP. This is explicitly adapted presentation, not historical timing.
- Six new public cases check the clock alias ABI, larger bounded service limits,
  and checkpoint matching/ownership/bounds. Six String Theory and nine Zot!
  private cases cover long runs, independent guests, dimensions, exact clock
  boundaries, fixed allocation traces, cancellation and reentrancy. Full suite:
  333 passing; compiler/module-free suite: 241 passing.
- Actual WPF acceptance passes String Theory alone, Zot! alone and switching
  both ways, with exact visible-image readback, restart and close while playing.
  Captured windows were inspected. All guests complete CLOSE/WEP with no live
  allocations, locks or pens. Research notes record hashes and local evidence.
- Group 3 is complete at its fixed tested settings. Hard Rain/Shapes, other
  settings, Rainstorm's flash presentation and historical fidelity remain open.

### 2026-09-19 - Magic reuses the heap and line renderer

- Created `codex/magic-player` from reviewed main `7427aaf`. Implemented Magic
  only, preserving the owner's one-module-at-a-time approach.
- Traced the original settings, history allocation and drawing loop. Supplied
  explicit controls `60/100/85/1`, producing 100 history slots, one update per
  call, a 76-update color interval and horizontal mirroring. The generic WPF
  speed selector is disabled for these fixed controls.
- INITIALIZE allocates 1,520 zeroed movable bytes; observed handle `0002` resolves
  to `0028:0424`. Existing bounded heap growth admits this request beyond the
  initial 1,024 bytes. No shared API, ABI, stack or rendering changes were needed.
- Each update erases two old lines, draws two new lines and overwrites one
  ten-byte history record. Original code controls ring wrap, endpoint motion
  and the color cycle. CLOSE clears black and frees the allocation.
- Six private tests verify 1,700 draws (1,507,579 instructions and 6,800 LineTo
  calls), every history/motion/color counter, independent deterministic guests,
  dimensions and cleanup. All 312 combined tests and 235 public cases pass.
- Actual WPF Magic-only, Magic-to-Lasers and Lasers-to-Magic acceptance passed,
  with bitmap readback, restart and close while playing. Inspected the MAGIC
  window capture; no allocations, locks or pens remained after cleanup.
- Added the typed profile/state and [execution notes](research/magic-execution.md).
  Fixed settings, direct RGB, host pacing and absence of historical fidelity
  comparisons remain explicit boundaries. String Theory/Zot! were not executed
  or enabled. Private modules, disassembly, test reports and captures stay ignored.

### 2026-09-19 - shared local heap and original Lasers

- Created `codex/local-heap-lasers` from reviewed main. Implemented only Lasers
  from the grouped heap candidates, following the owner's explicit selection.
- Added a CPU-independent per-guest allocator and four Win16 Local* services.
  Fixed handles equal near offsets; movable identities resolve to offsets.
  Caller DS is passed separately from stack arguments and checked against the
  owning heap. Free returns ranges to a coalescing free list, not the OS.
- Lasers requests `LocalAlloc(0042, 1836)` while its NE header reserves only
  1,024 heap bytes. Its profile opts into mapping the full bounded data segment
  before startup, then enabling growth into that tail as needed. This is an
  explicit host policy; no live descriptor resizing or compaction is claimed.
- Added F5 Tutorial 10 with visible x86: allocate, lock, write/read BEEF, unlock,
  free, reuse stale bytes, explicitly zero reused storage, and free again.
  The host independently reads the actual guest write before free. The same
  gateway and heap implementation serve tutorial and original module.
- The real module passes 1,100 draws including periodic regeneration: 6,690
  LineTo calls and 1,256,277 instructions before CLOSE; one live 1,836-byte
  allocation during playback, zero after CLOSE/WEP. Independent sessions,
  dimension boundaries, empty playback, hash rejection and cleanup pass.
- BLANK returns the SDK HSV_PAL request. The explicit profile accepts this for
  24-bit RGB drawing without claiming indexed-palette support. Regression tests
  found the same existing Spiral Gyra reply; its policy is now explicit too.
  Failed initialization and unknown drawing replies stop symbolically.
- Verified 306 combined tests and 235 public tests. Actual standalone LASERS
  window readback/restart/close and switching with Spiral Gyra in both directions
  pass. Shutdown leaves no local allocations/locks, global locks or owned pens.
  Source-authored tests and documents are public; AD inputs, Wine reference
  source, captures, disassembly and detailed reports remain ignored.
- Paused after this module with implementation and documentation uncommitted.

### 2026-09-19 - Fade Away Radar and the starting-image boundary

- Created `codex/fade-away-player` from clean main after PR #14. Added the
  verified Fade Away artifact to the shared session/catalog/WPF path, with
  fixed Radar settings, typed observations and a white initial image.
- Added `ModuleProfile.CreateInitialPixels` and checked copying through
  `PixelSurface.LoadRgb`. Other profiles retain black initial pixels. The
  image is supplied once per session, not restored per frame or on completion.
- No Windows API implementation was added. Ellipse/Rectangle/PatBlt imports
  from unused styles now bind to explicit unsupported entries and fail by name
  if reached; native tests verify those guards before argument decoding.
- Observed two sweep passes (step 2 then step 1), the original completion flag
  and one final black FillRect. Five sizes reach completion; the standard
  640x480 run takes 3,376 draws and 515,335 instructions through completion.
  Subsequent calls stay black. Fresh sessions start white and reproduce pixels.
- All 274 tests pass with compiler and four private-module suites. Actual WPF
  checks pass standalone Fade Away (no switching) and both switching directions
  with Rainstorm, including RGB readback, unsupported-file rejection, restart
  and close during playback. All completed guests release locks/pens.
- Preserved original one-time fade behavior rather than inventing a repeat
  animation. Only Radar is exposed. Original files and local captures remain
  ignored; work stops here for the owner's review.

### 2026-09-19 - Rainstorm, one module at a time

- Added a hash-specific Rainstorm profile and typed guest observations through
  the existing session/catalog/WPF path. Its fixed controls are strength 60,
  lightning 50, 52 drops and wind 40; the unrelated speed selector is disabled.
- Added shared stock BLACK_PEN lookup and PtInRect. POINT is passed by value,
  with Y/X push order decoded into a named X/Y value; managed implementations
  stay independent of emulator registers and stack return mechanics.
- All 261 tests passed with Watcom and all three original-module opt-ins.
  Rainstorm's 300-draw case executed 15,600 point tests and both lightning
  inversions; it peaked at one owned pen and completed CLOSE/WEP with no locks
  or pens remaining. Asymmetric negative-coordinate conformance cases verify
  marshaling, guest result stores, preserved registers and Pascal cleanup.
- Actual WPF acceptance passed in both switching directions with Spiral Gyra,
  including pixel readback, unsupported-file rejection, restart and window close
  during playback. Captures and original modules remain ignored.
- New finding: Rainstorm inverts the surface twice during a single DRAWFRAME.
  The current final-frame mailbox does not present the intermediate lightning
  image. Kept the actual API behavior and documented this presentation/timing
  boundary instead of inventing a flash duration. Paused after this increment.

### 2026-09-19 - whole-folder readiness sweep

- Created `codex/module-readiness-sweep` from committed readability work
  (`8a16729`). Re-scanned all 29 original modules; hashes match the prior census.
- Used the current loader and runtime in bounded, isolated research processes.
  Guarded unknown import slots permit reaching the first unsupported call;
  they do not invent API behavior. Eighteen load plans succeed and eleven fail
  on relocation/prologue requirements. All baseline processes finish within
  their watchdog; no production runtime or application code changed.
- Rainstorm succeeds through ten draws and shutdown with black-pen lookup and
  PtInRect adapters, with nonblack pixels and zero final locks/pens. Fade Away's
  Plain, Blinds, Radar and Mesh modes change synthetic initial pixels and
  complete; other styles expose null-brush/PatBlt gaps. These are research
  configurations, not supported WPF profiles or full compatibility proofs.
- An accelerated-clock Zot! probe reaches LocalAlloc after several idle calls.
  Gravity still loads a sound resource after a failed sound-open response.
  These observations prevent mistaking idle returns or muted sound for complete
  rendering support. Recovered AD_SND declarations improve the sound research
  position; AD_RSRC contracts and WIN87EM behavior remain unresolved.
- Added a metadata-only registry comparison utility, hash-matched baseline
  results, and a ranked report covering every file. Original binaries, SDK
  downloads, probe code and detailed raw results remain ignored locally.

### 2026-09-19 - runtime readability and contribution map

- Created `codex/readable-runtime`, then fast-forwarded it to merged PR #12.
- Moved the production import path out of the session into `Win16ImportGateway`,
  `Win16Stack`, `Win16RegisterConvention`, and `Win16ApiDispatcher`. Startup uses
  `LibraryStartupContext` and `SetUpPrologRegisters`; DOS interrupt responses
  remain a separate no-frame boundary. Service implementations remain CPU-free.
- Split profiles, playback contracts, trace types, and memory-layout policy into
  named files. Expanded compact argument/raster logic into descriptive steps.
  Kept tutorial 04/06 mechanics local and linked them to the reusable path.
- Added a navigation guide, register-purpose table, stack example, IntelliSense
  documentation, and contributor readability guidance. Extra SDK compatibility
  words remain unexplained; guest records and supported API scope are unchanged.
- All 237 tests passed with Watcom and both local modules, including three new
  startup/frame checks and the existing native-GDI and original-code checks.
  The first run exposed one obsolete diagnostic-text expectation; it now checks
  the shared gateway's accurate service-disabled diagnostic.
- The default 184-test suite also passes. WPF builds with zero warnings/errors.
  Core/Runtime XML documentation parses successfully, including descriptions on
  synthesized record properties; checked guide links resolve and diff whitespace
  checks pass. Interactive IDE hover and a new WPF UI run were not performed.
- The imported-call trace type and dispatcher moved from session-level types to
  explicit shared types; repository callers were migrated. This is a source API
  organization change, not a claim of backward compatibility for external users.

### 2026-09-19 - Spiral Gyra and the AD load menu

- The owner requested implementation of a second module and a Load AD file menu,
  with initial support restricted to the two known versions. Branched from main
  to codex/spiral-gyra-player. No commit/push requested for this work.
- Extracted the common runner and host record fields; retained typed Mondrian
  facade and deterministic tutorials. Spiral's six segments use dynamic host
  placement and its own record layout instead of reusing Mondrian offsets.
- Original Spiral initialized, rendered colored line patterns, and completed
  CLOSE/WEP. Added CreatePen, SelectObject, DeleteObject, MoveTo and LineTo to
  the existing Win16 implementation and registry. No new dependency was needed.
- Solution builds without warnings. All 234 cases passed with compiler and both
  local module opt-ins. Private Spiral tests include repeatability, all five
  speed choices, pen reuse and cleanup. Mondrian's prior frame hashes still pass.
- Actual WPF runs verified switching Spiral -> Mondrian and Mondrian -> Spiral,
  invalid selection preserving playback, restart and close. Reports/images are
  under ignored artifacts/wpf-smoke; original files and output remain untracked.


### 2026-09-19 - WPF steps 4 and 5: actual window and original shutdown

- Step 4 committed the WPF host and single-frame transfer as 9f80f16. No guest
  state is touched from the UI; one sequential background task owns Unicorn.
- Step 5 executes original MODULE(CLOSE) and WEP(1) before native disposal on
  healthy Stop/close, and rejects guest cleanup after a fault. Stop cancels the
  host loop/pacer, allowing an in-flight bounded invocation to return first.
- Actual WPF smoke artifacts in ignored artifacts/wpf-smoke/step5 show 30 first
  presentations, exact WriteableBitmap readback, three presentations after Run
  again, and Closing while active. Both runs completed original shutdown; the
  last WEP returned AX=1, SP=1000, DS=0048 with zero locks. The window content
  rendering was visually inspected. These are local proprietary-output artifacts.
- Public and optional suites pass together (222 cases). Original default frame
  hashes remain asserted, and the console lessons retain their stopping points.
  Invalid-input WPF acceptance also failed promptly with the expected hash diagnostic
  and exit 1. No private inputs or generated images are staged.

### 2026-09-19 - WPF step 3: live timing and pacing

- The owner approved committing step 2 and completing steps 3-5 without further
  review pauses. Step 2 is committed as 079c8b0.
- Win16Api now reads an injected IWin16Clock. Existing defaults use the same
  per-request stepping clock; live timing uses monotonic elapsed milliseconds
  with DWORD wrap. DOS civil time is captured once at live session creation.
  Initialization validates the actual returned tick, without reading time again.
- FramePacer accounts for work time, waits cancellably, and resets late deadlines
  without catch-up bursts. Its cadence is host adaptation, not historical timing.
- Clock/pacer tests cover repeated reads, rollover, wall-clock changes, independent
  deterministic clocks, captured civil time, late deadlines and cancellation.
  Original code progresses when a manual live clock advances between invocations.

### 2026-09-19 - WPF step 2: bounded history and reusable buffers (awaiting review)

- Confirmed the owner's step-1 commit and clean branch before implementing only
  step 2. No changes to synthetic time, pacing, WPF, threading or CLOSE/WEP.
- Added DiagnosticOptions/DiagnosticHistory: a default 256-slot ring per record
  kind, chronological detached snapshots, zero-capacity counters-only mode and
  explicit full recording for bounded lessons. Session and native interrupt
  histories use the same policy. Lifetime totals are independent of retention.
- Instruction, service-history and drawing counters are saturating 64-bit
  values. Safety budgets use a separate per-invocation instruction counter;
  servicing an import/interrupt does not reset it. Initialization validation uses
  total interrupts, not retained records. Per-import counters have fixed keys.
- Added checked CopyRgbTo/CopyPixelsTo and PixelByteCount. The session never
  retains or exposes a caller buffer. Tutorial capture reuses two image arrays
  and swaps after a change. Its synchronous FrameSink now receives a borrowed
  ReadOnlySpan; retaining consumers must explicitly copy. PNG output is identical.
  Suppressed repeated string formatting when no diagnostic writer is supplied.
- Verified 169 default cases and 206 with both opt-ins. New tests cover ring
  order/wrap/snapshots, zero/full policies, buffer bounds/isolation, allocation-free
  copies, interrupt budget/retention, exact full-versus-recent results and totals,
  and a 5,000-draw original-code run with bounded history. Public copy and session
  copy paths allocate zero bytes during repeated copies into an existing buffer.
- Regenerated 30 default PNGs and compared their bytes and report contents to
  step 1: identical, including 11,859 instructions. This does not claim zero
  allocations throughout the emulator or prove hours-long native memory stability.
- Changes remain uncommitted for the owner's code review. Steps 3-5 have not begun.

### 2026-09-19 - WPF step 1: explicit session lifetime (awaiting review)

- Replaced callback-scoped `MondrianRunner.Execute` with a host-owned
  `MondrianSession`. Constructor prepares/maps only; Initialize runs original
  startup and initialization; Blank/DrawFrame preserve the same guest between
  ordinary C# calls. Disposal releases native resources once. Failed setup
  releases its partial engine, and interrupted lifecycle calls become Faulted.
- Moved session and existing SegmentedGuest into `AfterDarker.Runtime`, keeping
  Unicorn out of Core and removing future WPF dependence on the console app.
  Native asset restore/copy belongs to Runtime; apphost configuration remains
  per executable. Existing pinned dependencies and API behavior are unchanged.
- Lessons 08 and 09 now own sessions with using. Initialization-only behavior,
  clock inputs, pixel generation, captures and reports are preserved. Diagnostic
  snapshots have detached lists; pixel snapshots remain copies. Unbounded
  internal history and per-call allocations remain for the separate step 2.
- Eight new lifetime cases pass, along with existing suites: 159 default and
  190 combined cases. Verified fresh host output/native asset propagation and
  compared all 30 generated PNGs and the report with the pre-refactor capture.
- No clock/pacing, WPF/threading, cancellation or guest CLOSE/WEP work is included.
  No commit or push; stop for the owner's code review before proceeding.

### 2026-09-19 - tutorial 09: original Mondrian PNG capture

- Added four typed shared Win16 API implementations and opt-in drawing bindings.
  SetRect16/InvertRect16 use void returns; signed RECT16 coordinates and far
  pointers are decoded explicitly, with named-handle rejection and checked memory.
- Extracted shared `MondrianRunner` from lesson 08. Lesson 09 continues the same
  guest and HDC after initialization, calls BLANK then bounded DRAWFRAME, and
  compares RGB snapshots before counting/saving changed frames. Existing lesson
  08 remains initialization-only and its tests continue to pass.
- Added software RGB pixels, HDC registry, stock black brush, and dependency-free
  PNG writing with .NET zlib. No C# implementation generates Mondrian geometry.
  Capture uses speed 100, fixed civil time and synthetic ticks. PNGs, report and
  a local play/step HTML viewer stay in ignored artifacts; no private inputs or
  output media are tracked.
- Investigated reversed rectangle corners. A provisional one-pixel adjustment
  inferred from a Wine helper failed five modern Windows PatBlt comparisons.
  Corrected to the measured half-open sorted bounds for identity coordinates;
  ten native-oracle cases now pass. Guest RECT bytes are preserved verbatim.
  This documents a modern compatibility choice, not historical GDI equivalence.
- Default original run: 30 changed images in 30 draws; 11,859 instructions;
  SetRect=31, GetStockObject=1, FillRect=1, InvertRect=30; 66 locks and 66 unlocks.
  First rectangle `(367,430)-(307,284)` changes 8,760 pixels. Final RGB SHA-256
  `66D8954D3F8D6BD5BA311662C2D958E91CC614BEA8199C22A689A9791950EE59`.
- Verified 159 public tests and 182 with both opt-ins. New coverage includes
  all four drawing ABIs and failures, PNG round-trip scanlines, repeated original
  30-frame state/hash results, 180-frame original removal, slow timing gates, and
  intentional capture-budget exhaustion. Independent Python/Pillow inspection
  validated every saved PNG and matched report hashes; inspected final pixels.
- Execution budgets now apply per host invocation; cumulative instruction totals
  remain observable. Overall draw/image/dimension limits bound captures. No
  historical-first claim, Win3.1 visual equivalence, or CLOSE/WEP proof is made.

### 2026-09-19 — separate shared Win16 implementations for inspection

- At the owner's request, moved service bodies into `Win16Api`, with one
  readable method per API. Both Hello42 and Mondrian use that class. Removed
  the mixed `MondrianServices` class; kept metadata/marshaling in `Win16Imports`.
- Kept implementations instance-based because handle, heap, and clock state
  belongs to one guest. Static binding/ABI helpers carry no shared mutable state.
- Preserved Hello42's configurable version and LocalInit failure path, and
  Mondrian's backed handles, empty environment, tick policy, and reservation-only
  heap scope. Direct tests exercise implementations without emulator setup.
- Verified 138 public cases and 157 combined cases including compiled DLL and
  original-module regressions. No additional Windows API behavior was added.

### 2026-09-19 — tutorial 08: original Mondrian initialization

- Mapped all five prepared original segments and supplied caller/stack/gateway
  storage. Added a hash-specific typed host-record/state profile and checked
  resident global-handle registry. Kept native CPU code separate from services.
- Ran header startup and MODULE messages 12 and 0. Startup saved its instance;
  the guest accepted compatibility fields and consumed options through returned
  far pointers. All three phases returned with balanced frames and locks.
- Added five scoped Win16 handlers and DOS date/time responses. LocalInit checks
  the reserved zero-filled tail only; no allocator metadata or allocation API
  is implemented. All other imported services fail symbolically if reached.
- Synthetic protected-mode execution proved INT advances IP without a stack
  frame in Unicorn 2.1.3. The runtime enforces that contract before dispatching
  DOS requests and resumes without RETF/IRET. DOS 4.0 TIME.ASM and Wine 10.0
  declarations/global-handle code informed the handlers; no dependencies added.
- Default input observed time=2C1E2460, seed=00002460, tick=12345678, threshold=30,
  clear=1, rectangles=0, compatibility=1; 11 imports and three interrupts.
  Five speed inputs yielded thresholds 140/70/30/0/0 in original guest code.
- Added 18 public tests and seven opt-in local-module cases. Combined suite with
  Watcom and local input: 154 passing cases. Public inputs remain generated;
  local file is read in place and never copied into test outputs. Console
  path/prompt/trace use is verified; interactive Visual Studio remains manual.
- Stops after initialization. No original drawing, CLOSE, WEP, device context,
  or rendered pixels are claimed. Changes remain local for review.

### 2026-09-17 — tutorial 07: reconnect internal NE references

- Branched from merged tutorial 06. Extended the existing Core loader rather
  than adding another console app or an independent relocation implementation.
- Added deterministic segment placements, fixed and entry-ordinal target
  lookup, selector16/offset16/far16:16 chain writes, and typed per-write evidence
  with an observer callback. Tutorial 06 uses the same code through its binding
  adapter; no invented ABI is required for load-only import placeholders.
- Added an original three-segment NE metadata example and default/path/prompted
  modes with Enter-to-advance and explicit cancellation. The walkthrough
  explains source versus target versus next-chain addresses and debugger points.
- Verified Mondrian hash
  `781979da1a6a6fdf99eebec4dab67e7a645bfc8787be1671e20f13a8ca6b1aed`:
  44 relocation records become 66 writes, plus three export-prologue patches.
  An independent Python decoder agrees on all relocation replacements.
  Reports and original input stay ignored; no private bytes were added to tests.
- Added 22 unit and six tutorial cases. Default suite: 117 passed; Watcom suite:
  129 passed. Existing compiled-DLL execution remains a regression check.
- Normal output, step mode, and local-file preparation are verified. Interactive
  Visual Studio debugger use remains a manual check. This is preparation in
  managed arrays, not installed guest memory or original-module execution.

### 2026-09-17 — tutorial 06: load and call a compiler-built Win16 DLL

- Created `codex/tutorial-06-load-win16-library` from clean main after PR #6.
- Added a pure loading plan for segment copies/zero-fill, checked imported
  far-pointer chains, and recognized shared-data export prologues. Unsupported
  relocation forms and DLL modes fail instead of being silently skipped.
- Kept memory maps, GDT, register writes, guest callers, hook, host dispatch,
  return simulation, and observations visible in the new console lesson.
  Added normal and instruction-trace launch profiles and a detailed walkthrough.
- Source inspection of pinned Watcom LibEntry established DS/CX/DI/ES:SI inputs;
  inspecting Wine's loader established the export-prologue fixup. These are
  references, not vendored dependencies. No DOS services execute on this path.
- Observed startup -> LocalInit/GetVersion gateway calls -> LibMain -> caller,
  then HELLOWORLD -> caller store 42, then WEP -> balanced return. The runtime's
  actual data writes reflect the supplied Windows version. LocalInit remains
  a checked test double; MessageBox is an error trap.
- A compiled-byte mutation from 42 to 77 changes both AX and guest memory.
  Failed initialization leaves export result markers untouched. Tests check
  stack frames, cleanup, DS transitions, import arguments/returns, bounded
  failure, invalid selector rejection, and the error gateway.
- Verified 101 opt-in / 89 default cases and normal/trace CLI launch profiles.
  Interactive Visual Studio F5 remains a manual check. Generated binaries and
  the trace remain in ignored artifacts; no new packages or private inputs.
- Executed fixture SHA-256:
  `a2904e8332dd5232040b26ccd1ce446a76049dcced368ddce89625702d9c0c12`
  (1,034 bytes; compiler/fixture source unchanged from PR #6).

### 2026-09-16 — compiler-built Hello42 fixture

- Added original C source for `HelloWorld`, `LibMain`, and `WEP`, using Watcom's
  conventional Win16 DLL startup rather than constructing the NE bytes ourselves.
- Added a scoped build script with process-environment restoration and ignored
  outputs, plus three optional C# tests against the actual generated DLL.
- Build has zero compiler/linker warnings. Opt-in suite: 75 passed; default
  suite: 72 passed without compiling the fixture. Tutorial 05 reads the DLL.
- Recorded runtime dependencies and the distinction between header startup
  and named exports. Inspected compiled MOV AX,42/RETF, but did not execute it.

### 2026-09-16 — Watcom fixture branch and installation handoff

- Created `codex/watcom-win16-test-library` from clean, merged main.
- Recorded exact Open Watcom release/asset, size/SHA-256, portable extraction,
  per-process environment setup, and the vendor DLL smoke-build commands in
  `docs/watcom-toolchain.md`; linked it from README and agent instructions.
- The existing installation at `C:\tools\open-watcom\2026-09-01` builds the
  supplied vendor DLL as Windows NE. No execution compatibility was tested.
  A project-owned test DLL remains the branch's intended completion milestone.

### 2026-09-16 — tutorial 05: typed NE inspection

- Created `codex/tutorial-05-ne-inspector`, preserving prior uncommitted
  Mondrian research and DOS-reference notes. Added the lesson through the
  existing `ITutorial` interface, with an F5 profile and optional path argument.
- Added a CPU-independent Core reader/model for headers, segments, entry
  bundles, names, imports, raw fixups, and numeric/named resource metadata.
  A separate typed SDK call plan resolves MODULE by name rather than guessing
  an ordinal, and keeps DLL initialization distinct from lifecycle messages.
- Added generated fixtures and deterministic tests. The 72-case suite passes;
  private input files remain outside automated tests. All 29 local NE modules
  produce reports; Mondrian's startup/export addresses match the prior audit.
  Import identities and relocation counts also agree with the independent
  Python census for all 29 inputs, normalizing module-name case for comparison.
- Reported seven custom Mondrian resources without inferring their purpose.
  Resource bytes are not decoded or copied into public artifacts. Ordinal
  annotations reuse factual Wine 10.0 census metadata, clearly labeled as a
  reference rather than names/signatures found in the inspected file.
- Verified launch-profile execution and both prompted/explicit paths. No
  interactive Visual Studio F5 session was observed. No new packages, loader,
  service handlers, or original-module execution were introduced.

### 2026-09-16 — local DOS source reference

- At the owner's request, cloned Microsoft's MS-DOS repository into sibling
  `C:\repos\MS-DOS`, at revision
  `2d04cacc5322951f187bb17e017c12920ac8ebe2`. Verified origin, clean checkout,
  MIT license declaration, and date/time service source locations.
- Added a [source guide](research/dos-source-reference.md) and agent guidance
  to consult those sources when DOS behavior needs clarification, recording
  version/revision and pairing implementation evidence with API documentation.
- This is a research checkout only. No DOS build/execution, runtime dependency,
  or expansion of supported services was introduced.

### 2026-09-16 — Mondrian static lifecycle analysis

- Created `codex/mondrian-static-analysis` from the testing foundation branch.
  Added a hash-specific research inspector and a factual path report; no
  original module was executed and no runtime service was implemented.
- Followed NE relocation chains, all entry points, direct calls/branches, and
  the bounded lifecycle switch. Thirty roots decode without unresolved control
  transfers; Capstone and Iced agree on instruction lengths in those traversals.
- Separated five compatibility-error text imports and three diagnostic imports
  from the nine-service successful lifecycle. Imported placeholders still need
  bindings; excluded services should fail by name if reached.
- Found clock interrupts invisible to the import census, a timezone environment
  lookup, and tick calibration that cannot use a permanently constant clock.
- Recorded host field offsets/constraints, undefined return-value edges, the
  200-entry static rectangle history, and outstanding rectangle-semantics tests.
- Verified inspector structural invariants on the identified input. Research
  dependencies, original binaries, and generated full listings remain ignored.
  C# projects and runtime dependencies are unchanged; no new runtime proof is
  claimed. The owner's first milestone is visuals with fixed supplied options.

### 2026-09-16 — C# testing foundation

- Created `codex/foundation-unit-tests`, preserving the uncommitted import
  census work. The owner subsequently authorized committing and pushing both
  the census and test foundation for review before merging.
- Added MSTest.Sdk 4.4.1/Microsoft.Testing.Platform 2.4.1 with pinned dependencies
  and a .NET 10 test-runner selection. The generated test executable receives
  the same restricted CFG workaround as the tutorial executable.
- Extracted descriptor encoding and far Pascal word-frame decoding into a
  dependency-free Core library. Lessons still own their guest bytes, memory
  maps, hooks, register operations, and console success checks. Their new
  `Execute` entry points return actual observations for independent assertions.
- Added 32 cases for binary layouts, malformed input, word arithmetic bounds,
  near/far calls, gateway marshaling and guest stores, signed return extremes,
  handler failure, and the original tutorial entry points.
- Verified unit-test filtering/discovery and native execution through MTP.
  Temporary omitted argument cleanup caused two unit failures; temporary RET
  in place of RETF caused the far-call conformance failure. Sources restored.
- The full suite and four console launch profiles pass. Interactive Test
  Explorer remains a manual check. No Windows API mocks were added.

### 2026-09-16 — local import/API census

- Created `codex/ad-import-census` from the tutorial 04 branch for the requested
  inspection. Added an offline research inspector and factual reports; no
  emulator or Win16 service implementation changed.
- Read all `.ad`/`.dll` candidates under the ignored `ad/` directory. All 29
  parse as Windows NE; the two supporting non-executable files were skipped.
- Resolved Windows/WIN87EM ordinal names against Wine 10.0 export metadata.
  AD_RSRC's 59 distinct ordinal contracts remain unresolved. Ten AD_SND names
  are present in callers, but that does not recover their full ABI/behavior.
- Verified the inspector using generated ordinal/name imports, internal
  references, truncated inputs, an invalid module index, and unresolved imports.
  The complete collection passes structural checks. Original binaries remain
  ignored; the report contains hashes and metadata only.
- The scan supports a narrow initial guest context, not a claim that the whole
  collection needs no scheduling. Dialog re-entrancy and asynchronous sound
  need separate investigation when those modules become targets.

### 2026-09-16 — tutorial 04: host gateway

- Branched from merged tutorial 03 on `main` to `codex/tutorial-04-host-gateway`.
- Added `Tutorial04HostGateway` and its F5 launch profile in the existing app,
  with no new dependencies. The same descriptor setup stays visible in the
  lesson; a small typed service table makes the gateway binding inspectable.
- Observed two bounded stop/dispatch/resume cycles on one engine. Stack
  arguments, return addresses, hook timing/address, guest-only result stores,
  and final registers are asserted. Host dispatch runs outside the hook.
- Temporary negative mutations each exited 1: unknown gateway offset, incorrect
  argument offset, omitted Pascal argument cleanup, and a missing guest store.
  Restoring the source restored success; mutations are not committed.
- Tutorial 04's launch-profile run and regression runs of tutorials 01–03
  pass. Interactive Visual Studio F5 remains a manual check.
- This is a synthetic service using one fixed ABI and known stack descriptor.
  It adds no NE loader, real Win16 import, privilege transition, or renderer.

### 2026-09-16 — tutorial 03: protected-mode far call

- Branched from merged tutorial 02 on `main` to
  `codex/tutorial-03-protected-far-call`.
- Added `Tutorial03FarCall` and its F5 launch profile in the same console app.
  GDT construction, register setup, guest bytes, and assertions remain visible
  in the lesson. No new dependencies were added.
- Source inspection found Unicorn 2.1.3's `UC_MODE_16` register/start APIs assume
  real-mode addressing. The lesson uses `UC_MODE_32` with 16-bit descriptors.
  The observed run begins with offset EIP=0 and stops at the caller's linear
  completion address; both API conventions are documented in the code.
- Verified separate caller/callee/data/stack bases, captured callee CS/SP,
  four saved return bytes, restored CS:IP/SP, preserved DS/SS, and the guest's
  store of the returned AX into previously marked data memory.
- A temporary `RETF` to `RET` substitution fails with exit 1: CS stays `0010`,
  SP is only restored to `0FFE`, and result memory retains `0xCCCC`. Restored
  `RETF` passes with exit 0. The negative mutation is not part of the lesson.
- Tutorials 01 and 02 remain regression checks. No host trap, selector protection
  claim, privilege transition, or Win16 import support is introduced.

### 2026-09-16 — tutorial 02: guest stack and near call

- Branched from merged tutorial 01 on `main` to `codex/tutorial-02-stack-call`.
- Added `Tutorial02StackCall` through the existing `ITutorial` interface and a
  separate F5 launch profile; tutorial 01 remains the default lesson.
- Allocated guest stack memory explicitly in the lesson, initialized `SS:SP`,
  and checked the in-call stack pointer, saved return word, restored stack
  pointer, arithmetic result, segment registers, and final instruction offset.
- The guest captures its in-call `SP` in `DX`; no hooks, host callbacks, or
  intermediate host-driven stops are used.
- The tutorial 02 launch-profile run and tutorial 01 regression run pass.
  No protected-mode or far-call behavior is claimed or implemented.

### 2026-09-15 — tutorial 01: 16-bit addition

- Added one .NET 10 Windows x64 console app, a solution, a launch profile, and
  an `ITutorial` interface with an explicitly registered addition lesson.
- Kept the six guest bytes beside their assembly explanation. No private
  artifacts, hooks, gateway handlers, assembler, or NE parser are involved.
- Verified the two-instruction result and completion address, with bounded
  execution and explicit native-engine cleanup.
- Pinned the upstream .NET binding and native engine to 2.1.3. Automated the
  missing Windows DLL restore with archive/DLL hash checks.
- Diagnosed native fail-fast as CFG rejecting Unicorn's `longjmp` return path;
  `/GUARD:NO` on only the generated tutorial apphost allows successful execution.
  Recorded this process-level protection tradeoff and dependency licenses in
  `docs/tutorials.md`; Windows-wide settings are untouched.
- Automated launch succeeds. Interactive Visual Studio F5 and the owner's
  tutorial walkthrough remain to be observed; no later lesson has been started.

### 2026-09-15 — local test artifacts

- Designated the root `ad/` directory for private After Dark copies and
  supporting files used in local testing.
- Added a directory-wide Git exclusion so all contents, including files without
  legacy executable extensions, remain excluded from ordinary staging.
- Verified that no files under `ad/` are tracked or appear in the locally
  available Git history. This is repository hygiene, not an execution proof.

### 2026-08-30 — repository bootstrap

- Established the preservation and educational charter.
- Recorded the narrow Win16/After Dark product boundary.
- Serialized the proposed NE loader, import gateway, ABI, GDI surface, and host
  architecture.
- Marked protected-mode CPU-engine behavior as a required proof rather than an
  assumption.
- Added repository exclusions for private legacy modules and reference media.
