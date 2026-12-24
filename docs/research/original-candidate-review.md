# Next original modules · 2026-12-19

**Start with Wrap Around.** It tests a loader decision shared with Rose and
Down the Drain. All three then drew using the existing renderer plus small,
distinct additions described below. Starry Night has a working original entry
point and needs separate host work. Warp is the cheapest optional addition
outside [Milestone 1](../milestones/milestone-1.md).

## What ran

After Darker source `1d8945b`, pinned Unicorn 2.1.3, Windows x64. The 93
local `.AD` paths reduce to 65 SHA-256 identities. The recovered collection
contains all 65. The compiled registry and the user's configured folder both
yielded **18** through `SupportedModules.Artifacts` and
`AfterDarkLibrary.DiscoverAsync`. Of these, **14** match milestone primary
hashes. The other four are Can of Worms, Puzzle, Punch Out and Zot!.

The opt-in [probe](../../tools/ModuleReadinessProbe.cs) ran on each of the 65
in its own process. At 320×240 the 18 registered profiles each completed 30
draws, CLOSE=0 and WEP=1. Among the 47 others, 43 stopped in loading (29
additive relocations, 10 OS fixups, three export prologues, one segment count),
three in INITIALIZE (GraphStat, Sounder, Satori), and only Warp finished.
These are first failures. Reproduce the baseline using the
[original audit commands](windows98-readiness-audit.md#method-reproduction-and-limits)
with a fresh output directory.

The table below is **experimental**, using isolated copies of the loader and
probe. Each case ran 600 original DRAWFRAME calls at Ocuvera's 640×480 RGB24
size. Changed counts compare each completed RGB buffer with the preceding one,
starting at BLANK. Color counts include any non-gray pixel. All rows reached
CLOSE=0 with balanced stacks and zero tracked locks, owned GDI objects, DCs and
local allocations. The four DLLs also returned WEP=1. The EXE has no WEP.

| Candidate | Controls in record order | Changed | With color | Additional behavior exercised |
| --- | --- | ---: | ---: | --- |
| Wrap Around | 0, 350, 50, 0 | 599 | 583 | x87 sites, HSV_PAL on direct RGB, 5,830 LineTo calls |
| Rose | 90, 48, 0, 0 | 597 | 600 | x87 sites, two named raw resources, 14,400 SetPixel calls |
| Down the Drain | 100, 100, 1, 1 | 549 | 600 | x87 sites, rectangle subtraction, pattern input, 999 BitBlt calls |
| Starry Night | 40, 50, 1, 0 | 598 | 600 | EXE dispatcher, shared stack/data, bitmap metadata, zero BitBlt calls |
| Starry Night | 30, 50, 1, 0 | 595 | 600 | Same path plus 68 XOR bitmap copies |
| Warp, optional | 0, 30, 0, 1 | 600 | 600 | MODULESELECTED and small stars |
| Warp, optional | 0, 30, 2, 1 | 600 | 600 | MODULESELECTED and mixed sizes |

All cases used the probe's fixed civil time, AD version 200, square pixels and
a full 64 KiB automatic data mapping. Ticks advanced 16 ms **per read** except
for the small-star Warp run, which used 2,500 ms and made no clock imports.
The diagnostic ceilings were two million instructions and 4,096 service exits
per call, three-second native slices and a 120-second process watchdog for long
runs. Unknown callable imports trap on use. Production binding is stricter.
The captures show color curves, stars, windows and image motion. They establish
neither historical fidelity nor real-time throughput. Down the Drain inherits
color from its input. Counts above measure completed images before shutdown.

## The shared x87 question

**Artifact facts.** Wrap Around, Rose and Down the Drain contain 57, 227 and
283 OS fixups respectively. On these files the records have flags 7 and
address type 5. Subtypes 2–4 begin with WAIT and a segment override, subtype 5
with WAIT and an x87 opcode, subtype 6 with NOP and WAIT. Their code already
contains floating-point instructions. All three import WIN87EM ordinal 1.

**Experiment.** In private copies only, retain the stored instructions at
these sites. Leave WIN87EM fail-on-use. Each guest drew and closed without
reaching it. A second experiment changed just the host caller to execute
FNINIT before DLL startup. For each module, SHA-256 of the concatenated RGB
buffers across **120 draws** matched its run without FNINIT. The hook counted
one additional x87 instruction in each reset run. This checks sensitivity to
initial state on these paths. It cannot establish x87 precision or rounding
against the historical host.

**Production step.** Check exact identities, form, bounds, expected bytes and
overlap. Treat retained sites as inspectable loader decisions. Reject unknown
forms. Exercise a source-owned calculation through a gateway and resume, test
per-guest FPU state, and register WIN87EM as an explicit symbolic trap until a
path needs its register ABI. Avoid a global ignore rule. The diagnostic loader
only screened a subset of these conditions.

- **Wrap Around** used existing pen and line calls. A strict BLANK stopped at
  10. Accepting the SDK HSV_PAL request on RGB24 allowed normal drawing with
  the guest's own colors. Peak observed DRAWFRAME was 67 service exits. Verify
  repeated clears, pen lifetime and live pacing with zero delay first.
- **Rose** stopped at KERNEL #60. Its `RT_NAMETABLE` maps `SINT` and `SZT`
  to type 10 IDs 2 and 1. Reuse the resource catalog. The experiment mapped
  the actual payloads in guest storage, gave them resident handles and tracked
  FindResource, LoadResource, LockResource, GlobalUnlock and FreeResource.
  Keep name/ID lookup, instance checks, pointer lifetime, invalid handles and
  repeated releases covered by small fixtures. No general global allocator was
  needed here. Ocuvera's native Classic Rose is a separate implementation.
- **Down the Drain** stopped at GDI #64 even with drops and drain disabled.
  The guest makes three rectangular regions and calls CombineRgn with mode 4
  at S2:085F. Subtracting the overlap from the first rectangle leaves at most
  four nonoverlapping strips. The probe reused region handles and FillRect to
  exercise 575 subtractions and 104 FillRgn calls. Test signed edges, empty
  results, aliasing, complexity replies and deletion. The starting image was
  the generated Puzzle pattern. The guest performed the movement and erasure.

## Starry Night is inside the host

**Identity.** The nonresident name table of the preserved `ADW30.EXE`
exports `MODULE` ordinal 1, entry S3:F7F2. The same file has a type 2000
resource 20 naming Starry Night and type 1000 controls for building count,
height and the flasher. The dispatcher's jump table at S3:F85F selects
INITIALIZE → S4:97B4 after clock/seeding, BLANK → S1:3F42, DRAWFRAME →
S1:4094 and CLOSE → S1:40D0. Initialization clamps buildings to 0–100
and height to 5–95, matching the control descriptions. The executed frames
show the corresponding skyline, colored stars and rooftop light.

**Diagnostic host.** The first instructions derive DS from SS. The EXE's
automatic data and stack both name S5. A separate caller stack would direct
its globals into the wrong segment. The probe used S5 for both, SP=F000,
and supplied its instance selector at data offset 0560. It mapped the five
segments, left the stored floating-point sites in place, supplied the imported
constants for AHSHIFT, AHINCR and WINFLAGS (3, 8 and 0412h, selecting the
already supported INT 21h clock path), and entered MODULE directly. It skipped
EXE startup and never launched the desktop program. The original code loaded
bitmap 206. A bounded GetObject response described the 32×64 bitmap in the
host's RGB representation. BLANK returned PRIMARY_PAL (13).

**Why the second run mattered.** S1:43E9 counts 60 draws between opportunities
for a sprite. S1:4406 samples the guest RNG before the conditional copy at
S1:447F. A different building count changes how many random values BLANK
consumes. With the same clock, 40 buildings missed this path for 600 draws.
With 30, draw 60 failed on ROP 00660046h. Implementing SRCINVERT as source XOR
destination in the experimental copier let that same case finish. Preserve
both settings as regression tests. Test stopping while the sprite is active.

**Remaining contract.** Use an exact-hash-only embedded-module profile.
Validate SS, data, heap and stack separation, instance and constant choices,
clock behavior, bitmap metadata and XOR clipping. Cleanup must record actual
CLOSE and EXE disposal. A synthetic WEP success would misstate the execution.
Keep Starry Night in the investigation category until that path is supported.

## Selection and integration

**Warp** (`WARP.AD`) and **Wrap Around** (`WRAP.AD`) are different artifacts.
At 320×240, identical small-star controls produced zero color images in 60
draws without MODULESELECTED, and 600 of 600 with message 5 before
PREINITIALIZE. Make that step opt-in. No new drawing API was needed. Budget
BLANK and CLOSE separately. In a 640×480 60-draw small-star test BLANK took
274,607 instructions and CLOSE used 395 service exits. The 600-draw mixed-size
run peaked at 208 exits per draw and 1,410 at CLOSE. Default budgets are too
small. The [earlier 100-star failure](windows98-readiness-audit.md) still matters.

**Other selected originals.** With the diagnostic loader, Penrose reached
GlobalAlloc, Vertigo reached CreatePalette and Mountains reached GetAsyncKeyState.
A no-key response with fixed Mountain/Earth controls led to TextOut. Aquatic
Realm and Globe reached LockSegment, Clocks and Marbles reached INT 21h AH=30h.
The last four needed zero-addend selector relocations and recognition of the
already-relocated MOV AX,data-selector prologue, and all four reference
AD_RSRC. Flying Toasters Pro remained at its additive relocation in the
baseline and belongs to the ADXPL300/ADTOOL group. Across the collection 11
files reference AD_RSRC and 12 reference both ADXPL300 and ADTOOL. These are
potential reuse groups, with no proof that loading a helper suffices.

**Consumer.** The current sibling Ocuvera source references AfterDarker.Runtime.
The configured input directory contains all five artifacts. Ordinary new
profiles go through [SupportedModules](../../src/AfterDarker.Runtime/SupportedModules.cs)
and the existing shuffled inner bag after rebuilding and republishing. The
outer After Dark entry retains one slot. For Starry Night,
[discovery](../../src/AfterDarker.Runtime/AfterDarkLibrary.cs) currently filters
to `.AD`, and Ocuvera's `AfterDarkPlaybackCheck` assumes WEP. Extend both
boundaries narrowly. Verify each original through the installed host, rotation
to Whitney, restart and repeated stop using the
[integration procedure](../ocuvera-integration.md). No new host acceptance,
deployment or WPF playback was performed for this review.

## Evidence and limits

Private reports, probe source copies and captures are under ignored
`artifacts/candidate-review-2026-12-19/`. See `index.html` and the per-run
`runtime.json` files there. The following commands use the retained private
snapshot on the investigation machine. They recheck the evidence, reproduce
Rose's RGB comparison and exercise Starry Night past the first XOR operation.

```powershell
$review = 'artifacts/candidate-review-2026-12-19'
python "$review/verify-review.py"
python "$review/repeat.py" rose --frames 120 --fninit
python "$review/repeat.py" starry --frames 65
```

The snapshots are experimental and local only. A clean checkout contains the
baseline probe. No original files or captures belong in Git.
The [milestone manifest](../milestones/milestone-1.json) remains unchanged.
The older Python milestone checker expects a hash switch and compares runtime
counts with a summary that also includes Ocuvera status. This review instead
matched the compiled catalog, discovered hashes, probe results and manifest
primary identities directly.

| Artifact | SHA-256 |
| --- | --- |
| AD20/WRAP.AD | `5BE395E7C04CA464076380951F2B6784AA1F1E18575E62E2C71BB586DF9F1B7A` |
| AD30/ROSE.AD | `D880905B9968C29E26E3C28366E018FE1BE2C2A2FB3235EF2DA8130CCB704153` |
| AD20/DRAINO.AD | `63891148DA31989B27352A8C9ABC2788E776FC378E858E63340BC6B7CD79237B` |
| ADW30.EXE | `B3881912392A4A9324945AB7D82C17D306ED65D650FDED5638EB9FAF16DB2D18` |
| AD30/WARP.AD | `EF06487ABA54ED687771E3E151B8DDEC2F93E6A7C7BFBD91B4C68C10351E8AC7` |
