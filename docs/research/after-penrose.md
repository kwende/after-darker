# After Penrose: Mountains and the first Aquatic Realm calls

December 23, 2026. Private diagnostic experiments only. The supported
registry, installed application and [milestone counts](../milestones/milestone-1.md)
did not change in this investigation.

## Where to spend the next effort

**Mountains** is the shortest demonstrated path. **Aquatic Realm** is the
best way to test sharing an original helper DLL across several selections.
**Vertigo** and the optional **Satori** share a palette problem that the
helper also encounters during startup.

The extracted collection contained 65 distinct .AD files. Of these, 23
have a registered identity. Starry Night is a separate EXE. In a private
copy of the current [probe](../../tools/ModuleReadinessProbe.cs), the 42
remaining files ran in separate processes with 45-second watchdogs.
The 320×240 screen used RGB24, the host drawing region, diagnostic controls,
16 ms per clock read and accepted direct RGB palette requests. The loader
retained validated x87 sites, accepted zero-addend internal selectors and
recognized an already-relocated MOV AX,data-selector export prefix.
First stops were 27 in loading, 10 at startup, three during INITIALIZE,
one at BLANK and one at DRAWFRAME 1. These are first barriers under these
inputs. The experiments below change individual assumptions.

## Mountains

The subsequent [production run](mountains.md) supersedes this diagnostic
for support status, text handling and live timing.

The first draw polls USER #249 GetAsyncKeyState for button 1. With no
button down the guest reaches GDI #33 TextOut on draw 3 at (20,40) with
a geological progress message. The diagnostic returned failure for this
call and omitted the message. It honored GDI #6 SetPolyFillMode on the
single display by routing mode 2 to the existing winding scanline path.
Production needs DC-local state. The guest uses GDI Polygon for the terrain.

| 640×480 guest controls | Draws | First changed draw | Changed draws | Draws showing color |
| --- | ---: | ---: | ---: | ---: |
| Mountains, Earth, complexity 3, zoom 50 | 900 | 65 | 152 | 834 |
| Mountains, Earth, complexity 4, zoom 50 | 1,800 | 226 | 250 | 1,575 |

Both returned CLOSE=0 and WEP=1 with balanced stacks and no tracked
allocations, locks or drawing objects. Complexity 3 began a second image.
Complexity 4 held the same image from draw 700 through 1,800. Check live
pacing and regeneration before choosing a profile. Preserve the progress
message or explicitly document an adaptation. No production speed or
historical fidelity claim follows from these deterministic tests.

## Aquatic Realm and the shared library

AD20/AQUA.AD and the local Aquatic Realm.ad.dll have the same bytes.
AD30/FISH3.AD is Fish Pro. Its first stop is an additive imported offset
in S2:0295. It imports 134 distinct ADXPL300 identities and three ADTOOL
identities. Flying Toasters Pro uses that family too. These are import
counts, not counts of services known to execute.

Aquatic Realm imports 34 AD_RSRC identities. It shares 29 with Globe,
Clocks and Marbles across all four files. Each of the four used four
zero-addend selector relocations. On the experimental startup path all
four attempted to load WIN87EM, reached its ordinal 1 with BX=0 and BX=3,
then requested movable shared global blocks of 2, 20 and 81 bytes.
The latter observations depend on the diagnostic replies below.

Two separate experiments tested the [original helper](ad-rsrc-investigation.md).

1. **Helper startup alone.** In isolation the original startup returned
   AX=1 after 2,043 instruction visits. It requested and freed a movable
   35,000-byte block and built a 256-entry palette. Two live blocks and
   two locks remained at the startup boundary. No shutdown was attempted.
2. **Original calls across two images.** The caller and original helper
   occupied distinct segment ranges in one guest. Only #73 and #74 were
   linked directly. This experiment skipped helper startup. Both small
   functions were inspected at their entry points before execution.
   The other helper calls trapped. Aquatic Realm passed 0020:0A03 to #73
   (S1:0090), which initialized fields there, including 255 at +5 and 1
   at +7. The original RETF restored the caller's DS and returned AX=0.
   During PREINITIALIZE, #74 (S1:00FA) saved the same far pointer in the
   helper's own data segment at 00D0:0714. Globe, Clocks, Marbles and
   Swans also returned from both calls with their own pointer values.

**The large allocation.** At 640×480, Aquatic Realm's INITIALIZE called
GlobalAlloc(0x0042, 1053624) at S2:0182. A zero result led to a 1,024-byte
allocation and GlobalCompact. In a second run the probe reserved 17 guest
segments under one opaque handle and stopped on any use except immediate
free. The next import was GlobalFree on that handle. The guest continued to
AD_RSRC #34. This repeated with controls 10/2/1/0 and 1/0/0/0. The branch at
S2:018B and free at S2:0193 support a capacity check. General access to
huge blocks remains unproven. No aquarium frame was rendered.

**Next proof.** Initialize both images in one guest with distinct data
segments, local heaps, resource identities and ordered cleanup. Verify the
same pointer exchange, then follow #34 (S2:0F5A) to the first required
graphics or resource operation. Avoid a blanket success reply for WIN87EM.

## Palette candidates

A temporary single logical palette and tagged RGB values allowed a
diagnostic palette lookup at presentation. Vertigo produced 120 changes
in 120 draws, including 102 AnimatePalette calls, but retained a 948-byte
local allocation after WEP. Satori's default trial timed out at 45 seconds.
Fields / Arizona / 16×16 / 2 knots produced 123 changes in 150 draws and
returned CLOSE=0 and WEP=1 with no tracked guest allocations or objects.
These trials require real palette ownership and index retention before
promotion. An RGB tag can collide with an ordinary color. Satori remains
outside Milestone 1.

## Diagnostic assumptions and provenance

The startup tests used resident data segments, Windows flags 0412h,
a synthetic module filename, distinct handles for movable blocks with
stable addresses, and diagnostic WIN87EM load and register-call responses
without implementing exception handling. The helper trial kept the
DS-independent #69 prefix, used a fixed INT 1Ah tick sample and tested
the DOS 4 version reply with zero OEM/user fields. See MS-DOS 4.0
revision 2d04cacc5322951f187bb17e017c12920ac8ebe2,
`v4.0/src/DOS/GETSET.ASM` (`$GET_VERSION`) and
`v4.0/src/DOS/MS_TABLE.ASM` (`MSVERS`). These choices isolate later calls.
They do not establish Windows 98 startup, relocation or FPU equivalence.

Private sources, per-run JSON and captures live under ignored
`artifacts/next-after-penrose-20261223/`. Key runs are `extra`,
`mount640small`, `mount640`, `fields150`, `pal2`, `cross74`, `aquaheld`
and `aquamin`. No original files or captures are included here.

| Artifact | SHA-256 |
| --- | --- |
| Mountains | `601D1799169530D319A625B40A18DFA7633B00E27518BB0B3DDDE02E1C44DC86` |
| Aquatic Realm | `91C06F1A7F8283D5811F63E964CBF6BBC6B2BEFFC3BBCD897023CDDA94A34440` |
| AD_RSRC | `901C15E7FA5E5D9F482806E9C535B3864DB56391CF42B74720AA0F859B60C1C8` |
| Fish Pro | `98623D04857958B44FA1D66EB4540940ECB56E5267EA9FBDB06242B20FE9E16D` |
| Vertigo | `E15A2A1F36B5411EE8D42668E478E45D53C7EE61B1668936EAEEB8A122928735` |
| Satori | `C526CE9829E7EDB20238584AB34973C8A29CA7C84D8E3EF3D1F9F661D3F40947` |
