# After Aquatic Realm

On December 24, 2026 we tried the five remaining [Milestone 1](../milestones/milestone-1.md)
primary images against `6028ad1`. These are diagnostic results. At the time of this probe none had a production profile.
[Clocks](clocks.md), [Globe](globe.md), [Vertigo](vertigo.md) and [Marbles](marbles.md) subsequently passed production and Ocuvera checks.

## First stops

The AD20 probes used a 640×480 surface and the original WIN87EM. Clocks,
Globe and Marbles also ran the same AD_RSRC as Aquatic Realm. The table gives
the four control words and the first failure in the unchanged runtime.

| Original | Controls | First stop |
| --- | --- | --- |
| Clocks | 1/0/40/1 | INITIALIZE, AD_SND!ADWLOADSOUNDFILE after 504 completed calls |
| Globe | 32768/40/0/0 | PREINITIALIZE, USER!IsWindow (#47) with a null HWND |
| Marbles | 50/100/50/0 | INITIALIZE, KERNEL #20 after a failed LoadLibrary |
| Vertigo | 2/50/50/30 | First DRAWFRAME, USER!RealizePalette (#283) |
| Flying Toasters Pro | No execution | Linking the AD30 image with ADXPL300 and ADTOOL rejected a shared-data export prologue |

The readback offsets below are hexadecimal DGROUP offsets for these
[exact revisions](../milestones/milestone-1.json). They let a follow-up
probe use the normal BitmapModuleProfile startup checks.

| Original | Instance | Compatibility | HDC | System pointer | Module pointer | Observed initialization interrupt count |
| --- | --- | --- | --- | --- | --- | --- |
| Clocks | 08F9 | 0120 | 08F3 | 08FB | 08F5 | 9 |
| Globe | 11BC | 02B4 | 11BA | 11B6 | 11B2 | 7 |
| Marbles | 080A | 011C | 080C | 0812 | 080E | [9](marbles.md#the-nine-interrupts) |
| Vertigo | 0972 | 002A | 095C | 0962 | 0988 | 3 |

## Why Clocks comes first

In a separate diagnostic build we let AD_SND report no sound handle.
The local ADMODULE.SDK/AD_SND.H line 108 declares a far Pascal function
taking one LPSTR and returning HSOUND. The probe consumed the far pointer
and returned zero without opening a file. Initialization completed. The
first draw needed a width-two LineTo. The original requests that pen at
S2:0223. Temporarily drawing it one pixel wide let us test the rest.

The original drew a moving mantel clock. At 600 draws we saw 300 changed
images, 1,800 LineTo calls and a clean shutdown. Of 44 global allocations,
four totaling **184 bytes** were released at DLL unload, just as in
[Aquatic Realm](ad-rsrc-investigation.md#the-184-bytes). No blocks remained.

### The case moved while the hands stood still

Every draw asks DOS for the date and time via INT 21h AH=2Ah and AH=2Ch.
The runtime supplies a single civil-time snapshot to keep startup reads
consistent. Counting different frames alone missed the frozen clock.

We advanced a manual time provider 50 ms before each draw and 5 ms on each
GetTickCount call. Only the source of DOS date/time replies during DRAWFRAME
changed between trials. We sampled the hand endpoints in the memory DC,
independently of the clock's position on screen.

| DOS replies | Draws | Changed images | Second hand endpoint at draws 1, 600, 1300 |
| --- | ---: | ---: | --- |
| Startup snapshot | 1,300 | 650 | (53,29), (53,29), (53,29) |
| Advancing session time | 1,300 | 715 | (53,29), (75,79), (67,26) |

The second run covered 12:34:56.070 through 12:36:01.020, including two minute
boundaries. Both trials shut down cleanly. MS-DOS 4.0 revision
`2d04cacc5322951f187bb17e017c12920ac8ebe2` dispatches these services to
`$GET_DATE` and `$GET_TIME`. The latter calls READTIME and returns CX:DX.
See the [pinned DOS sources](dos-source-reference.md).

The production work is to handle silent file requests, implement the two-pixel
stroke, and supply advancing civil time during playback while preserving
repeatable startup. Test the hands across time boundaries, then check the
profile, cleanup and rotation in both hosts. No experimental replies or
raster shortcuts were added to production.

## Other leads

These are the initial probe results. See the linked module records above for subsequent work.

- **Globe** passed initialization when the probe returned false for
  IsWindow(0). BLANK then reached KERNEL!lstrcpy (#88). Further needs are unknown.
- **Marbles** led into AD_RSRC at S2:16C2. LoadLibrary("GDI.EXE") returned
  our file-not-found value 2. The helper tests only for zero before passing
  that value to [GlobalSize (#20)](https://github.com/wine-mirror/wine/blob/wine-10.0/dlls/krnl386.exe16/krnl386.exe16.spec)
  at S2:16CE. It compares the request with 65535 minus the result. Establish
  what the helper needs from the GDI module before treating 2 as a handle.
- **Vertigo** still needs palette semantics and investigation of the
  [previously retained local allocation](after-penrose.md#palette-candidates).
- **Flying Toasters Pro** uses a different helper pair. Check the export
  prologue and data-segment assumptions before attempting a lifecycle call.
