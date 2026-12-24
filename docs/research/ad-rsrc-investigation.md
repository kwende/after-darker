# AD_RSRC: execute the original graphics helper

Investigated October 11, 2026. This is static artifact/code inspection, not a
successful load or execution test. No runtime support changed.

## Conclusion

Prefer a bounded experiment that loads the original helper into the **same guest
machine** as its caller. We do not need to understand and translate every exported
function to C#. We do need to provide its initialization environment and the
Windows services it actually reaches.

```text
original .AD code
    -> original AD_RSRC code, ordinary guest far call and return
        -> Windows import gateway
            -> C# memory/resource/GDI services
```

Guest-to-guest arguments, pointers, internal structures and stack cleanup remain
inside the emulated machine. C# marshaling is necessary when a call crosses into
a host implementation. This is materially different from embedding a native Wine
runtime or copying the helper's algorithms into managed code.

## Artifact facts

The privately supplied DLL has SHA-256
`901C15E7FA5E5D9F482806E9C535B3864DB56391CF42B74720AA0F859B60C1C8`.

- 30,736 bytes; NE single-data library; two code segments and one data segment.
- Module name `AD_RSRC`; description **Graphics Module Library**.
- 149 exported entries. WEP is the only named export found in the name tables;
  the descriptive labels below are our observations, not recovered function names.
- Startup S1:0110; automatic data S3; initial local-heap request 1,024 bytes.
- 49 distinct imports: 20 KERNEL, 20 GDI, 8 USER, 1 WIN87EM.
- 7 internal relocation records, 57 imported records, 93 OS-fixup records
  (floating-point subtypes 4, 5 and 6). This helper has no additive internal
  selector records, unlike Marbles. Its OS fixups still exceed our loader subset.
- Import identities are not all callable functions: KERNEL ordinal 113 is
  `__AHSHIFT`, an exported constant in the local Wine specification. Its six
  offset fixup sites must not receive an arbitrary gateway function address.

The inspection used the existing `tools/inspect-ne-imports.py` parser and local
Wine ordinal specifications in ignored `artifacts/import-census/`. Detailed JSON,
relocation annotations and disassembly are under ignored
`artifacts/ad-rsrc-analysis-2026-10-11/`; the local reproduction script is
`artifacts/inspect-ad-rsrc-local.py`. No proprietary bytes or listings belong in Git.
Linear listings are navigation aids, not complete control-flow graphs. The sampled
exports below were also decoded starting at their actual entry offsets.

## What it contains

| Export / address | Statically inspected behavior | Implication |
| --- | --- | --- |
| #17, S2:04FA | Looks up `resinfotable` of type `RESINFO`, loads it and saves resource handles in a supplied structure. | There is custom resource metadata beyond standard bitmap resources. |
| #58, S2:187C | Locks an outer global block and a nested block; builds DIB arguments; branches between `StretchDIBits` and `SetDIBitsToDevice`; unlocks afterward. | Running this code can preserve its buffer layout/argument construction, but we still need the reached DIB drawing API. |
| #79, S2:262A | Creates a compatible DC, obtains a stock object, selects a palette and performs conditional cleanup. | A stateful graphics convenience layer, not just raw resource lookup. |
| #88-92, S2:48E2 onward | Small wrappers around resource lookup/load/lock/unlock/free. | Many exports are modest wrappers, not independent large subsystems. |
| #97, S2:306F | Loads a caller-supplied far pointer and returns the word at offset +8 in AX. | We need not recover the structure's complete schema merely to execute this accessor. |
| #134, S2:3B77 | Builds palette-related storage, calls `CreatePalette`, stores state, and cleans up on failure. | Palette state can be a startup requirement, even before a module draws. |
| #143, S2:4820 | Polls `GetTickCount`, counts iterations between changes, and saves a derived value. | Reasoned interpretation: timing calibration. |
| #144, S2:48A0 | Uses that saved value to derive a bounded loop count and calls `GetTickCount` in the loop. | Reasoned interpretation: a delay helper; timing policy deserves an explicit test. |

Other imported services cover palette creation/entries/animation, bitmap-bit
transfers, bitmap/device queries, global allocation/reallocation, module loading,
profile reads and error messages. Embedded strings include `AD_PREFS.INI`,
`Palette`, `VerticalRetrace` and `SwapPalette`. Those strings do not prove that
all of these settings paths are used during our selected playback.

The binary supports the owner's resource-helper hypothesis, but the broader
description is a shared graphics/resource/state utility library. The full set of
149 exports has not been assigned semantic names or exhaustively traced.

## Initialization is real work

The entry at S1:0110 conditionally calls `LocalInit`, clears uninitialized data,
issues `INT 1Ah` with AH=00 and `INT 21h` with AH=30, queries `GetWinFlags`, and
runs compiler initialization machinery. It then calls the routine at S1:0000.
The latter contains this successful path:

1. Attempt `GlobalAlloc(2, 35000)` and immediately free the successful allocation.
   Its allocate/free use looks like a capacity check; that motivation is inferred.
2. Call S2:3B77 with 256, initializing palette-related state.
3. Call S2:4820, the timing-calibration routine.
4. Perform conditional `UnlockSegment` cleanup and return success.

This does not exhaustively resolve indirect compiler initialization calls.
WIN87EM and floating-point initialization remain open. It does establish that
loading the image and jumping straight to arbitrary exports would skip state that
some helper routines use.

Our interrupt adapter currently implements only INT 21h date/time services
AH=2A/2C. Our clocks either advance per query or track elapsed host time. A clock
which advances on every query can produce zero counted calibration iterations;
a clock frozen throughout startup would trap the helper in its polling loop.
The existing instruction budget bounds failure, but does not provide correct
timing semantics. Inspect the consequences before choosing any adaptation.

## What must change in our runtime

The reusable seam already exists:
`NeLoadPlan.CreateWithImportResolver` accepts an import-to-far-pointer resolver.
It can resolve an AD_RSRC ordinal to the helper's relocated export address,
while resolving Windows imports to host gateways. No new CPU instruction is
needed to distinguish a call between DLLs from another ordinary far call.

The orchestration currently assumes one loaded DLL:

- `AfterDarkSession` owns one load plan, data selector and startup/WEP lifecycle.
  Introduce module identities and dependency initialization/cleanup order.
- `SessionMemoryLayout` allocates host slots immediately after one module's
  segments. Allocate nonoverlapping slots for both images first.
- `SegmentedGuest.Map` only maps before descriptor installation. Preloading known
  dependencies is feasible without dynamic loading, but global allocation needs
  a bounded storage/selector strategy, and reached `LoadLibrary` calls need a
  deliberate policy.
- `Win16ApiState` has one local heap and one module resource catalog. Track
  module-specific data/heaps/resources while sharing the guest address space,
  global handles and GDI object universe.
- Existing `LoadBitmap` reads a resource catalog directly into a host bitmap.
  AD_RSRC's lower-level `FindResource` / `LoadResource` / `LockResource` path needs
  resource identities and readable guest storage. A resource's instance argument
  must identify the correct DLL, not implicitly the screensaver or the helper.
- Existing global blocks can be locked/unlocked but are not a general allocator.
  Startup already supplies evidence for real global allocation/free semantics.
- Prove the helper's floating-point fixups/register ABI and newly reached services.
  Imports also include `GlobalReAlloc`, palette APIs and DIB APIs; their presence
  alone does not establish when or whether our selected visual path uses them.

The modules share one stack. Their export prologues establish the appropriate DS;
our loader already supports the relevant single-data prologue mechanism. Preserve
that behavior for every loaded image. Sample helper exports end in plain RETF
and use caller cleanup. Executing both caller and callee preserves that convention
without inventing a Pascal C# signature for every AD_RSRC ordinal.

Color-only playback does not eliminate palettes: the library can use them to
represent color images and maintain state. Keep the existing color policy while
implementing whatever palette behavior the selected path demonstrates it needs.

## Proposed bounded proof

1. Use two source-built Win16 fixtures to prove dependency import resolution,
   distinct DS values, shared pointer visibility, far return and cleanup.
2. Load the exact original AD_RSRC image and drive its own startup under a
   watchdog, adding only observed missing services. This isolates the helper from
   Marbles' additional loader/algorithm requirements.
3. Exercise a small export with a checked guest structure, then one resource/DIB
   operation. A tiny accessor success does not prove whole-library support.
4. Load Marbles with the helper, trace the reached Windows calls, and reassess.

Recommendation: run the original helper before considering a C# port of its
ordinal API. This exchanges proprietary helper reconstruction for bounded
multi-module loading and shared Win16 services. It does **not** establish that
those underlying services are already sufficient, or promise a particular
completion time. The earlier [Marbles assessment](marbles-readiness.md) remains
an assessment; this investigation narrows one of its major uncertainties.
