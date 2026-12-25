# Five original modules in production

December 20, 2026. The [candidate experiments](original-candidate-review.md)
identified paths worth implementing. The measurements below come from
`SupportedModules.Open` and the same runtime Ocuvera consumes.

## Identity and control choices

These are SHA-256 identities for user-supplied files. The controls are host
choices in AD_MODULE word order. They need no modified guest instructions beyond
normal relocations and DLL export setup.

| Original | Input | Controls | SHA-256 |
| --- | --- | --- | --- |
| Wrap Around | `WRAP.AD` | 0, 350, 50, 0 | `5BE395E7C04CA464076380951F2B6784AA1F1E18575E62E2C71BB586DF9F1B7A` |
| Rose | `ROSE.AD` | 90, 48, 0, 0 | `D880905B9968C29E26E3C28366E018FE1BE2C2A2FB3235EF2DA8130CCB704153` |
| Down the Drain | `DRAINO.AD` | 100, 100, 1, 1 | `63891148DA31989B27352A8C9ABC2788E776FC378E858E63340BC6B7CD79237B` |
| Warp | `WARP.AD` | 0, 30, 2, 1 | `EF06487ABA54ED687771E3E151B8DDEC2F93E6A7C7BFBD91B4C68C10351E8AC7` |
| Starry Night | `ADW30.EXE` | 30, 50, 1, 0 | `B3881912392A4A9324945AB7D82C17D306ED65D650FDED5638EB9FAF16DB2D18` |

## Behavior and evidence

The deterministic run used 640 x 480 RGB24, AD version 200, square pixels,
96 DPI and 16 ms per tick read. Each row covers 600 completed DRAWFRAME
calls. Changed images are compared with the last complete image starting
at BLANK. Color requires at least one pixel with unequal components.

| Original | Changed | Color | Evidence from the guest |
| --- | ---: | ---: | --- |
| Wrap Around | 599 | 583 | 5,830 LineTo calls, crossing multiple clears |
| Rose | 597 | 600 | 14,400 SetPixel calls |
| Down the Drain | 549 | 600 | 575 rectangular subtractions |
| Warp | 600 | 600 | 8,977 brush creations with cleanup |
| Starry Night | 595 | 600 | 68 XOR blits, including a sprite at draw 60 |

All five returned CLOSE=0. The four DLLs returned WEP=1. The runtime checks
SS, SP, BP, caller DS, returned AX and locks on guest returns. Shutdown
also checks for outstanding raw resources, GDI objects, memory DCs and
local allocations. The standalone WPF smoke passed 30 presentations,
bitmap readback, restart and closing while active for each original.

The seven PNG captures per profile at draw 1 and every hundredth draw
matched the private diagnostic captures byte for byte. Visual review showed
a multicolored line envelope, fine dotted curves, a tiled spiral around a
drain, a sparse expanding star field and lit windows under colored stars.
This compares two implementations of the host contract on the same modern
engine. It leaves historical timing, palette fidelity and x87 rounding open.

Two longer checks distinguished branches that a short run would miss.
Down the Drain still had visible, changing pixels at each 500-draw sample
through draw 12,000. With 40 buildings the same clock produced zero sprite
copies across 600 Starry Night draws. Building count changes how many random
values BLANK consumes before the later sprite decision.

## Why the loader changed

The OS fixup marks a decision about floating-point execution. On these
specific files the stored instruction already addresses an x87. The exact
profile opts into retaining those bytes. `NeLoadPlan` checks stored-code
bounds, flags 7, address type 5, zero second target, the subtype-specific
byte pattern and overlap with every other patch. It records before and after
bytes, even when equal. Counts are 57 for Wrap Around, 227 for Rose, 283 for
Down the Drain and 48 for ADW30. Other profiles retain strict loading.
WIN87EM ordinal 1 remains a symbolic trap. A source-owned fixture verifies
floating-point state isolation and a calculation across an import and resume.

## Host decisions

- **Wrap Around** requests HSV_PAL. The host accepts this reply on direct
  RGB and draws with the guest's own pen colors.
- **Rose** resolves the names SZT and SINT through RT_NAMETABLE to raw type 10
  IDs 1 and 2. The host maps both into guest selectors. Load publishes a
  resident block, Lock returns a guest pointer and GlobalUnlock balances it.
  Free retires an unlocked handle. No general GlobalAlloc behavior is implied.
- **Down the Drain** starts from Puzzle's generated RGB grid. It never reads
  the desktop. A rectangle minus another rectangle is at most four disjoint
  strips. Read both operands before replacing the destination so aliases work.
  Fill each strip with the specified brush under the DC's current clip.
- **Warp** receives message 5 between DLL startup and PREINITIALIZE. The
  color path depends on this order. The mixed-size 30-star profile allows
  1,000,000 instructions per call, 512 ordinary service exits and 4,096
  during CLOSE. Higher star counts remain unverified.
- **Starry Night** runs the exported MODULE at S3:F7F2. It loads DS from SS.
  S5 therefore holds both data and the stack, with SP=F000h above the
  reserved heap and room for the declared stack. The host supplies its
  instance selector at 0560h and the offset constants AHSHIFT=3, AHINCR=8
  and WINFLAGS=0412h. This profile retains the supported DOS clock path.
  The December 24 [GetWinFlags check](ad-rsrc-investigation.md#windows-flags-and-the-next-load-request)
  found that 0413h instead reaches unsupported KERNEL #102 (DOS3Call)
  during INITIALIZE. Both forms of the flags use the profile's 0412h.
  The original desktop entry point never runs. Unreached application imports
  trap by name. The guest loads bitmap 206 and receives a BITMAP16 describing
  the guest bitmap with a null bits pointer. SRCINVERT applies source XOR
  destination, so a second copy restores the previous pixels. A focused test
  stops at the first copy on draw 60 and checks bitmap and DC release.
  Only the real CLOSE is recorded for this host. It has no WEP.

## Reproduction

From the After Darker checkout with the owned collection under `ad/` run

```powershell
$env:AFTER_DARKER_MODULE_DIRECTORY = (Resolve-Path ad).Path
$env:AFTER_DARKER_FIVE_CAPTURE = "$PWD\artifacts\five-originals\frames"
dotnet test --project tests/AfterDarker.Tests/AfterDarker.Tests.csproj -p:TestLocalFive=true
python tools/audit-milestone-1.py
```

The capture variable is optional. The metadata audit checks registrations
and paths only. See the [Ocuvera evidence](../ocuvera-integration.md) for
the independent installed-host check. All private inputs, images, logs and
bundles stay outside version control.
