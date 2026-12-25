# Milestone 1: selected original After Dark screensavers

Approved by the owner on **2026-09-27**. This is the current v1 scope and takes
priority over the older whole-collection candidate lists. Additional modules
are optional after this milestone, at the owner's discretion. This is a scope
decision, not a commitment to support every After Dark release through 1999.

The deliverable is these **26 original screensavers running in After Darker and
integrated into the Ocuvera Toasters collection**, alongside its existing scenes.
The owner authorized integration of the already supported subset on October 4;
the remaining original modules still retain their existing scope.

## Current position

On December 24, **21 of 26 selections** ran in After Darker and passed
local playback, rotation, restart and shutdown in the published Ocuvera
single-file saver using offscreen windows. The five
remaining selections have identified artifacts and unresolved compatibility
work. See the [five new profiles and their evidence](../research/five-originals.md)
and [integration record](../ocuvera-integration.md).

The runtime supports **26 originals in total**. Can of Worms, Punch Out, Puzzle,
Warp and Zot! are outside the fixed list. Warp was added as an optional original
alongside this batch. It leaves the approved 26 selections unchanged.

## Approved list and identity audit

Paths in this table are relative to the private extracted `AFTERDRK` collection.
The [machine-readable manifest](milestone-1.json) records full SHA-256 identities,
duplicate local paths, original requested names, aliases, and dated evidence.
It preserves the owner's order; order is not a mandated implementation sequence.

| # | Milestone name | Identified artifact | Current runtime state |
| --- | --- | --- | --- |
| 1 | Starry Night | `ADW30.EXE` embedded `MODULE` | **Supported** with skyline, stars and XOR sprite |
| 2 | Rose | `AD30/ROSE.AD` | **Supported** with two named raw tables |
| 3 | Spheres | `AD30/SPHERES.AD` | **Supported**: shaded color spheres, clearing after 100 spheres |
| 4 | Aquatic Realm | `AD20/AQUA.AD` | **Supported** with [AD_RSRC and WIN87EM](../research/ad-rsrc-investigation.md#the-184-bytes). Verified fish, mirrored sprites, live playback and DLL cleanup. |
| 5 | Clocks | `AD20/CLOCKS.AD`; `AD30/CLOX3.AD` is an alternative version | Unimplemented. Diagnostic clock and moving hands in an isolated build. Needs silent sound-file handling, two-pixel lines and live DOS time. |
| 6 | Down the Drain | `AD20/DRAINO.AD` | **Supported** over a generated color pattern |
| 7 | Fade Away | `AD20/FADE.AD` | **Supported**: Radar effect over a white image |
| 8 | GeoBounce | `AD20/3DBOUNCE.AD` | **Supported**: shaded tetrahedron profile |
| 9 | Globe | `AD20/GLOBE.AD` | Unimplemented. Reached IsWindow. A null-window probe then reached lstrcpy. |
| 10 | Gravity | `AD20/GRAV.AD` | **Supported**: four colored balls, silent |
| 11 | Hard Rain | `AD20/RAIN.AD` | **Supported**: five-drop profile |
| 12 | Lasers | `AD20/LASER.AD` | **Supported**: three-ray profile |
| 13 | Magic | `AD20/MAGIC.AD` | **Supported**: 100-line trail, horizontal mirroring |
| 14 | Marbles | `AD20/MARBLES.AD` | Unimplemented. Reached a GDI.EXE size check in AD_RSRC after LoadLibrary returned an error. |
| 15 | Mondrian | `AD20/MONDRIAN.AD` | **Supported** |
| 16 | Mountains | `AD20/MOUNTAIN.AD` | **Supported**. [Earth, complexity 3, zoom 50](../research/mountains.md). Thirteen settled landscapes in three minutes live. |
| 17 | Nocturnes | `AD20/NOCTURNE.AD` | **Supported**: colored eye sprites |
| 18 | Penrose | `AD20/PENROSE.AD` | **Supported**. [Original Random tiles](../research/penrose-regions.md), seven minutes live and a controlled stop inside draw 125. |
| 19 | Rainstorm | `AD20/RAINSTOR.AD` | **Supported**, including intermediate lightning presentation |
| 20 | Shapes | `AD20/SHAPES.AD` | **Supported**: color profile with direct-RGB adaptation |
| 21 | Spiral Gyra | `AD20/SGYRA.AD` | **Supported** |
| 22 | Stained Glass | `AD20/STAINED.AD` | **Supported**: fixed color controls |
| 23 | String Theory | `AD20/STRING.AD` | **Supported**: three groups of 100 strings |
| 24 | Vertigo | `AD20/VERTIGO.AD` | Unimplemented. Reached RealizePalette on first draw. Palette work and cleanup remain. |
| 25 | Wrap Around | `AD20/WRAP.AD` | **Supported** with direct RGB colors |
| 26 | Flying Toasters | `AD30/TOASTER3.AD`, internally **Flying Toasters Pro** | Unimplemented. Linking with ADXPL300 and ADTOOL rejected a shared-data export prologue. |

“Prior loader barrier” refers to the September 20 execution audit of the same
hash, not a newly executed probe or an exhaustive missing-feature list. The
manifest retains the original diagnostic text. Existing support is grounded in
the current [production registry](../../src/AfterDarker.Runtime/SupportedModules.cs)
and earlier execution/test records, not filename matching.

## Naming decisions and version boundaries

- **Mondrias → Mondrian.** Both the embedded title and registered profile say
  Mondrian. The requested spelling is retained as an alias in the manifest.
- **Spyral Glyra → Spiral Gyra.** `SGYRA.AD` contains the title Spiral Gyra,
  matching our existing profile. No new module is implied by the spelling.
- **Geo Bounce → GeoBounce.** This is the existing `3DBOUNCE.AD` profile.
- **Flying Toasters:** our identified artifact is **Flying Toasters Pro**,
  resident module `TOASTPRO`. Target that available version for this family;
  do not claim to have identified or supported a separate classic version.
- **Clocks:** both Clocks and Clocks 3.0 are present as different hashes. The
  older `CLOCKS.AD` is the starting target, not a requirement to support both.
- **Aquatic Realm:** `AQUA.AD` matches the original local
  `Aquatic Realm.ad.dll` byte for byte. `FISH3.AD` identifies itself as Fish Pro
  and is not silently substituted for Aquatic Realm.
- **Wrap Around** and **Warp** have distinct hashes, profiles and original
  dispatchers. Only Wrap Around belongs to Milestone 1. Down the Drain uses
  `DRAINO.AD`. Flying Toilets uses `TOILET.AD`.
- **Starry Night** runs via the preserved ADW30 host's exported `MODULE` at
  S3:F7F2. The executable is parsed as data. Its dispatcher runs inside the
  guest, with S5 supplying both SS and DGROUP and a real CLOSE on shutdown.

One verified version per selection is sufficient, consistent with the owner's
acceptance of older or updated modules. Preserve distinct versions and record
any target change by hash; do not overwrite binaries or silently broaden the
milestone to every variant. The proposed Pro/older-Clocks choices are explicit
starting targets and can be changed without expanding the 26-name scope.

## Completion criteria

For each selected screensaver:

1. Identify the original artifact and any required helper/resource versions.
2. Execute original guest code through the shared runtime with a supported
   color-playback profile. Fixed options and documented host adaptations remain
   acceptable; optional audio, grayscale and complete original option dialogs
   are not requirements.
3. Verify initialization, representative animation, clean bounded shutdown and
   relevant memory/ABI/rendering behavior. Record visual review and any known
   fidelity limits. A loader pass or a few surviving draws is insufficient.
4. Register the supported identity and preserve the educational console and
   standalone WPF host as consumers of the same implementation.

Then complete the [Ocuvera integration acceptance work](../ocuvera-compatibility.md):
package consumption, stable original-module identities, user-supplied file
discovery, selection/rotation alongside native scenes, copied frame delivery,
bounded execution and awaited shutdown, one guest mirrored across displays
through a shared bitmap, and the published
Windows x64 `.scr`/native-dependency path. Integration needs its own evidence;
it does not follow automatically from WPF playback.

The white starting image remains the supported Fade Away input. Desktop capture
is a future enhancement, not a newly added blocker for this milestone.

## How this changes the next work

The [candidate runs](../research/original-candidate-review.md) reached
GlobalAlloc in Penrose, CreatePalette in Vertigo and keyboard/text services
in Mountains after retaining x87 sites. Penrose now uses the shared heap,
polygon regions and its own instruction budget. Mountains now reuses the
polygon scanlines and has per-DC fill mode, status text and a no-input policy.
Aquatic Realm now runs with AD_RSRC and WIN87EM. Clocks, Globe and Marbles
run those same guest libraries. [The five remaining probes](../research/after-aquatic.md)
put Clocks first. Its original code completed the full lifecycle in a diagnostic
build, and the hand coordinates provide a direct test of timekeeping.

For the remaining choices, focus tracing and shared-service work on these names.
Use the [WineVDM tracing assessment](../research/winevdm-tracing-assessment.md)
when an unknown API contract affects cost or correctness. Do not make completion
of an exhaustive suite-wide trace or Wine port a prerequisite to progress.

## Audit evidence

September 27 verification read current private files, calculated SHA-256, checked
NE signatures/resident names, inspected relevant embedded titles, and compared
exact identities to `SupportedModules.Identify`. All **25 standalone primary
artifacts** match their September 20 audit hashes; the additional Clocks version
is preserved separately. At that audit, thirteen primary identities matched supported profiles and the
registry contained 17 supported identities. The September 28 refresh finds
**fourteen selected profiles and eighteen total**, after adding Spheres.

Earlier runtime evidence is linked from the
[65-module audit](../research/windows98-readiness-audit.md),
[current status](../current-status.md), and
[test guide](../testing.md). The original scope audit did not execute guests. The September 28 Spheres work
adds six local execution cases (359 tests including the public suite) and a
passing WPF playback/readback and lifecycle smoke. Ocuvera verification followed in October and December.

Recheck local identities and registry status with:

```powershell
python tools/audit-milestone-1.py
```

Update this document and the JSON manifest together when a selected profile or
integration status advances.
