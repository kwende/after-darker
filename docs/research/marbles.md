# Marbles

The production profile uses the hash-checked AD20 `MARBLES.AD` and the
same two guest DLLs as Aquatic Realm. It supplies controls 50/100/50/0,
uses the original color artwork and runs silently. Supported guest sizes
range from 320Ã—240 to 800Ã—600. [Ocuvera](../ocuvera-integration.md#marbles)
presents a mirrored 640Ã—480 surface.

## The three memory checks

The AD20 [Marbles revision](../milestones/milestone-1.json) and the
AD_RSRC and WIN87EM pair used by Aquatic Realm ran with controls
`50/100/50/0` and a 640Ã—480 guest display. These are diagnostic settings.
At S2:077C, 079D and 07BD Marbles calls AD_RSRC ordinals 50, 54 and 55.
The helper computes `BITSPIXEL Ã— PLANES` at S2:13A8. Each caller supplies
a base and a multiplier. With the current host, depth is 24 Ã— 1.

| Check | Computation in bytes | Observed result |
| --- | --- | --- |
| Global | 50,000 + 1,000 Ã— 24 | GlobalAlloc succeeds and GlobalFree releases the trial block |
| GDI | 1,000 + 100 Ã— 24 | GDI.EXE instance 0138h, GlobalSize returns 4,096 |
| USER | 256 + 0 Ã— 24 | USER.EXE instance 0140h, GlobalSize returns 4,096 |

The latter two paths share AD_RSRC S2:16AE. It loads the named library,
rejects zero, tests `65535 - GlobalSize(instance) >= requestedBytes` and
calls FreeLibrary. This appears to estimate segment growth room. It does
not measure fragmentation or unused space inside the segment. Previously
LoadLibrary returned error 2, which passed the helper's zero test.

## Compatibility model

[Win16Api.Libraries](../../src/AfterDarker.Core/Win16/Win16Api.Libraries.cs)
lazily maps one zeroed guest page per system instance. This size is a host
choice. There is no legacy GDI or USER heap image. Each selector is a
resident block handle, disjoint from the guest's owned allocations. The
guest's page budget covers both pages. Each explicit LoadLibrary acquires
one reference. FreeLibrary drops one reference while the system instances
and static dependencies remain pinned for the guest lifetime. No guest
name reaches a filesystem lookup.

KERNEL #20 uses the existing block registry for resident and allocated
blocks. It returns the guest-visible length across all selectors, excluding
mapping padding, or zero for an invalid handle. See the Windows 3.0 SDK
[GlobalSize](https://www.pcjs.org/documents/books/mspl13/win/w3sdkr1/#:~:text=DWORD%20GlobalSize)
and [FreeLibrary](https://www.pcjs.org/documents/books/mspl13/win/w3sdkr1/#:~:text=void%20FreeLibrary)
entries, pinned Open Watcom `h/win/win16.h` lines 731, 758 and 801, and the
[synthetic gateway tests](../../tests/AfterDarker.Tests/Conformance/MarblesGatewayTests.cs).

## The first resize

The original completed both size queries and releases by call 55, then
reached 597 completed Windows calls during startup and initialization.
That included 16 CreateCompatibleBitmap and 10 BitBlt calls. Call 598
was KERNEL #16 from AD_RSRC S1:0336.

| Call | Observed arguments or return |
| --- | --- |
| GlobalAlloc | 16 bytes, flags 2042h, returned handle 02ACh |
| GlobalLock | Returned pointer 02A8:0000 |
| GlobalHandle | Recovered 02ACh from selector 02A8h |
| GlobalUnlock | Returned zero |
| GlobalReAlloc | 32 bytes, flags 0000h, returned 02ACh at 0040:033B |
| GlobalLock | Returned 02A8:0000 again at 0040:0347 |

The first run stopped before the resize returned. The rerun accepted
0000h as a size change preserving the movable block and its shared owner.
The [growth path](../../src/AfterDarker.Core/Win16/GuestGlobalBlocks.Heap.cs)
still requires an unlocked movable allocation and a single selector.
The pool clears newly visible bytes even when the caller omits
`GMEM_ZEROINIT`. This is a host policy. See the Windows 3.0 SDK
[GlobalReAlloc entry](https://www.pcjs.org/documents/books/mspl13/win/w3sdkr1/#:~:text=GlobalReAlloc%28hMem).

## The nine interrupts

All 16 zero-flag resizes returned the original handles. The largest request
was 64 bytes. Of 1,157 completed imports, 21 were in AD_RSRC startup, 12 in
module startup, 4 in PREINITIALIZE and 1,120 in INITIALIZE.

Marbles returned AX=0 from INITIALIZE. The subsequent
[host check](../../src/AfterDarker.Runtime/AfterDarkSession.cs) observed
zero outstanding global locks and **9 interrupts** against the diagnostic
profile's expectation of **7**. Counting starts after dependency startup
and includes the module's DLL entry and initialization messages.
The first run stopped before BLANK. Tracing again with seven still in
place showed nine deliberate INT 21h instructions. The following guest
addresses apply to this load order.

| Visit | Phase | Caller and address | AH | Observed DOS request |
| --- | --- | --- | --- | --- |
| 1 | DLL startup | Marbles 0008:002A | 30h | Get version, AX=0004h |
| 2 | DLL startup | WIN87EM 0030:267D | 35h | Read vector 02h, ES:BX=0030:2726 |
| 3 | DLL startup | WIN87EM 0030:268F | 25h | Set vector 02h to 0030:2726 |
| 4 | DLL startup | WIN87EM 0030:26A4 | 25h | Set vector 75h to 0030:26B8 |
| 5 | DLL startup | WIN87EM 0030:00E4 | 25h | Set vector 3Eh to 0008:0250 |
| 6, 8 | INITIALIZE | Marbles 0008:1425 | 2Ah | Date, CX:DX=07C9:060F |
| 7, 9 | INITIALIZE | Marbles 0008:1438 | 2Ch | Time, CX:DX=0C22:3800 |

The module calls the two wrappers at S1:154D and S1:1559, supplying
separate buffers on its stack. Both pairs returned the deterministic
June 15, 1993, 12:34:56 sample. Each INT resumed two bytes later with
the stack and flags preserved. The second date/time pair accounts for
the difference. The four WIN87EM calls count because they occur during
the module's DLL entry. The earlier 27 dependency interrupts do not.

See the [DOS 4.0 sources](dos-source-reference.md) at revision
`2d04cacc5322951f187bb17e017c12920ac8ebe2`, GETSET.ASM `$GET_VERSION`,
`$GET_INTERRUPT_VECTOR` and `$SET_INTERRUPT_VECTOR`, and TIME.ASM
`$GET_DATE` and `$GET_TIME`. No service changes were needed.

## Diagnostic playback

The [Marbles profile](../../src/AfterDarker.Runtime/Modules/MarblesProfile.cs)
expects nine. The [original-file test](../../tests/AfterDarker.Tests/LocalLibraries/MarblesTests.cs) checks the DOS service sequence, vector numbers,
repeated call sites, changing pixels and shutdown. The shared count and
lock checks are unchanged.

| Draws at 640Ã—480 | Changed images | Imports | Successful resizes | Live global blocks after shutdown |
| --- | --- | --- | --- | --- |
| 600 | 599 | 24,062 | 37 | 0 |
| 3,600 | 3,596 | 127,212 | 793 | 0 |

Each draw was compared to the preceding image, starting with BLANK.
Captures show ten silver bumpers and colored marbles accumulating below.
The longer run completed 11,053 global allocations. The guest freed
11,049 and module unload reclaimed four blocks totaling 184 bytes.
The silent sound service declined 497 play requests. These two runs used deterministic time and a software surface.

## Board lifetime

**Artifact.** The original AD20 module's own description calls the
stationary obstacles pins. The private After Dark SDK `MODULE.H` line 88
defines `RESTART_ME` as 3 and asks the host to reinitialize the module.

**Observation.** In a longer deterministic run, draw 6,181 exceeded 4,096
service exits. With an 8,192 limit it returned after 7,386 imports,
including 1,351 allocations, 1,220 frees and seven BitBlts. Reissuing
BLANK in a separate test at draw 601 left all 147 live blocks intact.
The number of small objects was the immediate constraint. By draw 10,200,
1,681 live blocks accounted for only 23,754 bytes of payload.

With all 2,048 dynamic slots available, GlobalAlloc returned zero to
AD_RSRC at 0040:02AE on draw 10,454. Marbles released its board and
returned 3. Five blocks remained. Calling CLOSE and then the WEPs retired
all five, balancing 59,268 allocations. This demonstrates one reason for
this request. Other guest conditions may also trigger it.

**Host policy.** [MarblesProfile](../../src/AfterDarker.Runtime/Modules/MarblesProfile.cs)
limits the module to 768 dynamic slots to contain the cost of the late
frames. The GDT still has its usual size. At 640×480 the same deterministic
run reached the guest's own restart path at draw 4,435 with 2,931 imports
in that draw. All 14,754 global allocations were retired at shutdown.
Live timing and pin layouts can change when a board fills.

Marbles also reuses single-page mappings. At draw 7,200 the same
full-size diagnostic took about 199 seconds without reuse and 72 seconds
with it, with matching heap counters and 303,620 imports in each case.
These are local timings, sensitive to machine load. See the
[pool invariants](../architecture.md#dynamic-guest-storage).

**Playback.** [AfterDarkPlayback](../../src/AfterDarker.Runtime/AfterDarkPlayback.cs)
completes the old lifecycle and releases the engine before opening a
fresh guest on the same worker. The UI keeps its bitmap and the next
board's BLANK replaces the last complete image. A failed call or failed
shutdown propagates. Only Marbles opts into this reply. The
[private tests](../../tests/AfterDarker.Tests/LocalLibraries/MarblesTests.cs)
exercise the original code. See [testing](../testing.md) for local inputs.
