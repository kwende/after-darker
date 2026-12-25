# Clocks

The supported original is the AD20 `CLOCKS.AD` in the
[Milestone 1 manifest](../milestones/milestone-1.json). The local `Clocks.ad`
is byte-identical. The AD30 `CLOX3.AD` is a different revision.
[ClocksProfile](../../src/AfterDarker.Runtime/Modules/ClocksProfile.cs)
uses controls 1/0/40/1, a 320×240 through 800×600 guest surface, the nine
observed root startup interrupts and a 200,000-instruction limit per call.
The [initial investigation](after-aquatic.md) records the DGROUP offsets.

## What draws the clock

The original module runs with AD_RSRC and WIN87EM in the same guest as in
[Aquatic Realm](ad-rsrc-investigation.md#the-184-bytes). The guest prepares
the clock artwork and draws three hands into a memory DC before blitting
the result to the display. The host supplies time, graphics services and
a silent sound-device response. It computes no hand angles.

- S2:05E7 calls AD_SND!ADWLOADSOUNDFILE. The private SDK header `AD_SND.H`,
  line 108, declares a far Pascal call with one LPSTR and a word HSOUND.
  The [sound shim](../../src/AfterDarker.Core/AfterDark/UnavailableAfterDarkSound.cs)
  consumes the pointer and reports no handle without accessing a host file.
- S2:0223 requests a two-pixel solid pen. LineTo uses the existing wide
  polyline rasterizer, centered between pixel rows for even widths. Each
  covered pixel receives one raster operation. The [stroke comparison](../../tests/AfterDarker.Tests/Conformance/StainedGlassRasterTests.cs)
  checks 200 examples per width against modern Windows GDI within a one-pixel
  neighborhood before clipping. This is a software approximation.

## One local-time sample per draw

The [first probe](after-aquatic.md#the-case-moved-while-the-hands-stood-still)
showed that changing images can conceal stationary hands. INT 21h requests
the date (AH=2Ah) and time (AH=2Ch) on each draw. See MS-DOS 4.0 revision
`2d04cacc5322951f187bb17e017c12920ac8ebe2`, [TIME.ASM](dos-source-reference.md#starting-points-for-mondrian)
`$GET_DATE` and `$GET_TIME`. The latter calls READTIME and returns CX:DX.

Startup keeps a single snapshot for consistent seeding. Before entering
each DRAWFRAME, [the dispatcher](../../src/AfterDarker.Runtime/Calls/GuestInterruptDispatcher.cs)
takes one local-time reading for both calls, even when midnight falls between
them. Wall-clock changes apply at the next draw. Win16 elapsed time and
BIOS ticks advance independently. Deterministic sessions keep their fixed
civil time. This sampling policy is a host adaptation.

## Evidence from the original

[Private tests](../../tests/AfterDarker.Tests/LocalLibraries/ClocksTests.cs)
drive the wall clock independently of the startup tick loop. These are
coordinates from the original LineTo arguments in the memory DC, before
the case is positioned on screen. The center is (64,54).

| Local time | Hour | Minute | Second |
| --- | --- | --- | --- |
| 12:34:56 | (68,34) | (53,79) | (53,29) |
| 12:35:01 | (68,34) | (50,78) | (67,26) |
| 12:36:01 | (70,35) | (47,76) | (67,26) |
| 23:59:59 | (62,34) | (61,26) | (61,26) |
| 00:00:00 | (64,34) | (64,26) | (64,26) |

All three sizes (320×240, 640×480, 800×600) produced the same endpoints.
The last two times use a separate scripted jump to just before midnight.
CLOSE and WEP completed with no live blocks. Of 44 allocations, the same
four shared blocks totaling 184 bytes were released at DLL unload.

On December 24, 2026 a three-minute live 640×480 player run completed
7,779 draws and 3,980 image changes. WPF presented 30 frames, restarted,
presented four more and closed while playing. [Ocuvera acceptance](../ocuvera-integration.md#clocks)
covers the published single-file saver separately.

```powershell
$env:AFTER_DARKER_WIN98 = (Resolve-Path ad/windows98-2026-09-20).Path
dotnet test --project tests/AfterDarker.Tests -c Release -p:TestLocalLibraries=true --filter "FullyQualifiedName~ClocksTests"
```
