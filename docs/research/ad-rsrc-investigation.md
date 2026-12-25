# AD_RSRC: execute the original graphics helper

See the [shared library implementation and current proof](#shared-library-implementation).
The [December 24 Aquatic Realm trace](#aquatic-realm-calls-through-a-table)
shows why an export list misses part of the interface. The October 11 sections
describe static inspection and the runtime as it stood then. See also the
[December 23 startup and cross-image trials](after-penrose.md#aquatic-realm-and-the-shared-library).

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

## Shared library implementation

The session now accepts explicit [GuestLibrary](../../src/AfterDarker.Runtime/GuestLibrary.cs)
inputs. For a profile under development the wiring takes this form.

```csharp
var helper = new GuestLibrary("AD_RSRC", GuestLibrary.AfterDarkResourcesSha256, helperBytes);
var math = new GuestLibrary("WIN87EM", GuestLibrary.Win87EmSha256, win87EmBytes);
using var session = new AfterDarkSession<MyState>(moduleBytes, profile, libraries: [helper, math]);
```

The example assumes a matching profile and locally supplied bytes. No helper
is auto-discovered or included in the package. See the [code map](../runtime-code-map.md)
for entry points. A complete Aquatic Realm profile remains future work.

| Proof | Result |
| --- | --- |
| [Source-built chain](../../tests/AfterDarker.Tests/Conformance/SharedLibraryTests.cs) | SAVER → HELPER → LEAF starts leaf first. Named and ordinal calls write through a caller pointer and return with the original DS and stack. All three heaps use the same numeric local handle. WEP frees each in reverse order. Failed startup prevents the consumer running. |
| [Private file tests](../../tests/AfterDarker.Tests/LocalLibraries/SharedLibraryTests.cs) | All four selected AD20 images resolve their AD_RSRC imports into the original DLL. Aquatic Realm has 59 patched sites for 34 distinct exports. Other unknown services remain diagnostic traps, including Clocks' named sound request. |
| Isolated original calls | Enter Aquatic Realm at S3:00D4. Original #34 constructs a stack object. Supply that object's address at BP+22h for the separate S3:0746 call site. Indirect #36 issues FindResource, LoadResource and FindResource. All 4,752 bytes behind the locked handle match Aquatic Realm's own catalog. This test skips both startups and intervening configuration. |
| Session with ordinary services | [Original WIN87EM](#original-win87em), AD_RSRC and Aquatic Realm all return success from startup. The helper [creates its palette](#logical-palette-lifetime). The two clients [finish startup with different lock counts](#automatic-data-segment-locks). PREINITIALIZE passes. INITIALIZE [allocates and frees a large block](#multi-segment-allocation), [checks display size](#display-checks-and-palette-preferences), [reads a preference and releases the screen DC](#vertical-retrace-and-the-screen-dc), [uses RESINFO](#resource-table-and-stock-palette), [selects DEFAULT_PALETTE](#palette-selection-and-the-sea-floor-key), [loads the sea floor bitmap](#the-sea-floor-bitmap), [tiles it across the guest display](#the-sea-floor-on-the-guest-display), [prints the spawning message and transfers two plant sprites](#the-spawning-message). [All 73 bitmaps transfer](#the-monochrome-masks). AQUA [allocates working pairs](#working-bitmaps-and-the-first-pixel-read), then [mirrors the sprites and animates the aquarium](#mirrored-sprites-and-swimming-fish). [Module unload](#the-184-bytes) releases the final four blocks. |

The loader handles a zero-addend internal selector as one site. A nonzero
addend still fails. A relocated MOV AX,DGROUP is accepted only with matching
selector relocation evidence. AD_RSRC's DS-independent #69 at S2:2265 is
preserved only for the pinned hash. Linked images can look up custom resources
by instance, type and ID. One mapping per requested entry stays resident
within the bounded guest pool. Load publishes its handle, and Free withdraws
it after the final unlock. Duplicate simultaneous loads remain unsupported.

Run the private checks with the [collection layout](../virtualbox-file-transfer.md#optional-windows-libraries).

```powershell
$env:AFTER_DARKER_WIN98 = (Resolve-Path ad/windows98-2026-09-20).Path
dotnet test --project tests/AfterDarker.Tests -c Release -p:TestLocalLibraries=true --filter "FullyQualifiedName~LocalLibraries"
```

**Separate diagnostic experiment.** The ignored probe in
`artifacts/shared-libraries-20261224/dual` used the new linker and resource
service with the [earlier experimental service responses](after-penrose.md#diagnostic-assumptions-and-provenance),
temporary movable handles, palette/DC replies, the capacity reservation and
the preference default. AD_RSRC and Aquatic Realm each returned AX=1 from
startup in one guest. PREINITIALIZE returned and INITIALIZE reached original
#37 and LockResource before an unhandled GetDeviceCaps index 2 (TECHNOLOGY).
This establishes neither integrated production startup nor drawing or shutdown.

## Startup interrupts

The pinned helper executes INT 1Ah/AH=00h at S1:013E, saves DX and CX at
DGROUP offsets 0016h and 0018h, and tests AL. At S1:015A it executes
INT 21h/AH=30h and saves AX at 001Ah. The next imported call at S1:015F
is KERNEL #132 (GetWinFlags).

- **BIOS time.** The [PC BIOS contract](https://fd.lod.bz/rbil/interrup/bios/1a00.html)
  returns ticks since midnight in CX:DX. We scale elapsed time within
  the day to 0x1800B0 ticks using integer arithmetic. The first read sets
  a baseline. AL reports a subsequent midnight once and clears on read.
  A live session adds monotonic elapsed time to its initial civil time.
  Deterministic sessions keep that time fixed. Neither consumes GetTickCount.
  The helper's nonzero-AL branch writes to 0040:0070. No BIOS data area is
  mapped or required for the observed first read.
- **DOS version.** The [DOS 4.00 reply](dos-source-reference.md#ad_rsrc-and-the-dos-version)
  sets AX=0004 and BX=CX=0000, preserving DX.

**Observed with ordinary services.** At 12:34:56, the original helper got
CX:DX=000C:9568 and AL=0, then AX=0004 with DX still 9568. Both interrupts
returned to the next guest instruction.

## Windows flags and the next load request

**Contract.** [Microsoft's Windows Programmer's Reference, GetWinFlags, page 4-232](https://www.bitsavers.org/pdf/microsoft/windows_3.0/Windows_Programmers_Reference_1990.pdf#page=401)
specifies a parameterless DWORD return and requires WF_PMODE in standard
mode. The pinned Open Watcom `h/win/win16.h` lines 271–286 and 756 provide
the flag values and declaration. KERNEL #132 returns DX:AX through the normal
gateway. The linker uses the same guest setting for the low-word constant
`__WINFLAGS` (KERNEL #178).

**Host choice.** The default 0413h advertises protected mode, a 286,
standard mode and an x87. This adds WF_PMODE to the earlier diagnostic
0412h. The [embedded Starry Night profile](five-originals.md) retains 0412h
because adding that bit there takes an unsupported DOS3Call path.

**Observed in the original helper.** The [private trace test](../../tests/AfterDarker.Tests/LocalLibraries/SharedLibraryTests.cs)
checks the return to S1:0164 and the two stores at S1:0169 and S1:0174
following the protected-mode and x87 tests. The helper then reaches the
LoadLibrary call at S1:1262 with DS:02C0 pointing to `WIN87EM`. This is a
runtime library request, distinct from linking the static AD_RSRC imports.
Advertising an x87 still leaves a runtime initialization contract.

## Original WIN87EM

**Artifact.** The 12,800-byte Windows 98 collection `WINDOWS/SYSTEM/WIN87EM.DLL`
has SHA-256 `30D6B965D45EDDF306268C9526B01494DF4841B8B530BAB2654C379E1CF49DB2`.
S1 contains startup at 0058h, `__FPMATH` (#1) at 002Ah and WEP (#2) at 0089h.
S2 holds data. The header names no automatic DGROUP. The code loads S2 through
selector relocations and restores caller DS. Its only module reference is
KERNEL. Six offset fixups import `__WINFLAGS` by name. AllocDStoCSAlias (#171)
and FreeSelector (#176) remain symbolic traps. Neither was called in these runs.

**Session policy.** Aquatic Realm and AD_RSRC both statically import WIN87EM #1.
The [linker](../../src/AfterDarker.Runtime/GuestLinker.cs) directs both sets of
sites to the same original entry and starts WIN87EM first. Only this hash opts
into manual DS setup. Its data selector serves as the guest instance handle.
The [Windows 3.0 SDK LoadLibrary contract](https://www.pcjs.org/documents/books/mspl13/win/w3sdkr1/#:~:text=HANDLE%20%20LoadLibrary)
and Open Watcom `win16.h` lines 415 and 758 give the name argument and return
convention. KERNEL #95 reads a bounded, NUL-terminated far string, returns AX
and removes four argument bytes. Only already started, statically pinned images
are visible by bare resident name, case-insensitive, with optional .DLL.
Missing files return 2 and paths return 3. Successful handles start at 32.
There is no recursive loading, host lookup or dynamic unloading.

**Observed on the Aquatic Realm path.** The [private tests](../../tests/AfterDarker.Tests/LocalLibraries/SharedLibraryTests.cs)
run the same caller with and without the math DLL.

1. Without it, LoadLibrary returns 2. AD_RSRC goes on to call WIN87EM #1
   and hits the named trap. A successful LoadLibrary reply alone cannot
   implement that call.
2. With it, WIN87EM saves vectors 34h–3Eh and sets 34h–3Dh using the
   [DOS vector services](dos-source-reference.md#win87em-and-interrupt-vectors).
   Its startup returns AX=1. AD_RSRC then receives instance 0030h at S1:1267.
3. AD_RSRC S1:1275 calls #1 with BX=0. WIN87EM reads vector 02h, sets 02h
   and 75h, and returns AX=0. S1:1283 calls #1 with BX=3. WIN87EM installs
   AD_RSRC S1:1289 in vector 3Eh. Both far calls restore AD_RSRC's DS.
4. Control returns to the helper's initialization code and reaches the
   allocation at S1:1574, detailed below.

**Separate shutdown proof.** A source-built client calls original #1 with
BX=0, 3 and 2. The last operation restores vector 02h. The original WEP
restores the eleven saved entries 34h–3Eh and preserves its incoming AX.
Vector 75h remains local to the discarded guest. This test does not enter
an exception handler, verify Windows 98's type-6 fixup policy or establish
Aquatic Realm initialization, drawing or shutdown.

## Movable filename buffer

**Session trace.** AD_RSRC S1:1574 passes 81 to the helper at S1:029A.
KERNEL #15 at S1:02A9 receives flags 2042h. Open Watcom `win16.h` lines
424–432 identify GMEM_MOVEABLE, GMEM_ZEROINIT and GMEM_SHARE. In the
Aquatic Realm run, GlobalAlloc returns handle 010Ch. GlobalLock at S1:02B5
returns 0108:0000. The helper stores the pointer at DS:040C and takes
the success branch. At S1:15AC the call to KERNEL #49 GetModuleFileName
passes the instance saved from DI at S1:0110, the buffer pointer and a
limit of 80.

**Independent release test.** The [private tests](../../tests/AfterDarker.Tests/LocalLibraries/SharedLibraryTests.cs)
also run S1:1574 through the pointer store in isolation and check all 81
zero bytes. The test supplies that saved pointer as the argument at
SS:[BP+6] to the wrapper at S1:0369. Original S1:02C6 obtains the selector
from the pointer and calls GlobalHandle, GlobalUnlock and GlobalFree.
The recovered handle matches the allocation. The block disappears from
the registry and guest memory. This deliberately joins two call sites
to test ownership. The full startup trace never reached this release.

**Host choice.** The [global heap](../win16-implementations.md#global-allocations)
uses distinct movable handles with stable backing storage. All linked images
share the heap in one guest. This evidence requires neither compaction nor
sharing across guest sessions.

## Filename and palette setup

**Host choice.** [GuestModuleFiles](../../src/AfterDarker.Runtime/GuestModuleFiles.cs)
uses the collection's DOS names for the two pinned libraries,
`C:\WINDOWS\AD_RSRC.DLL` and `C:\WINDOWS\SYSTEM\WIN87EM.DLL`. The virtual
After Dark directory is flat, so this root is `C:\AFTERDRK\AQUA.AD`.
These names describe the guest environment. No host files are opened.

**Observed in the full startup trace.** The [private tests](../../tests/AfterDarker.Tests/LocalLibraries/SharedLibraryTests.cs)
verify that AD_RSRC passes its own instance. GetModuleFileName returns 22 in AX
at S1:15B1. The helper subsequently allocates and immediately frees a
35,000-byte movable block. This looks like a capacity check. It then
allocates and locks blocks of 512 and 1,028 bytes, then calls GDI #360
CreatePalette at AD_RSRC S2:3BE6.

**Isolated observations.** A separate test supplies the saved instance
and runs S1:1574 through S1:15B1. All 22 path bytes and the trailing NUL
match. Starting independently at S1:003E runs the original PUSH 256 and
the palette builder up to S2:3BE6. The far pointer on the stack addresses
the 1,028-byte allocation. The first two words are version 0300h and count
0100h, followed by 256 zeroed four-byte entries. This matches the pinned
Open Watcom `win16.h` LOGPALETTE and PALETTEENTRY layout at lines 1725–1738
and the CreatePalette declaration at line 2232.

## Logical palette lifetime

**Full session.** On the Aquatic Realm path, AD_RSRC passes 0118:0000
to CreatePalette and receives 0640h in AX at S2:3BEB. GlobalHandle
recovers 011Ch for selector 0118h. The original helper unlocks and frees
that 1,028-byte source block while the palette remains live. Its timing
routine at S2:4820 reads GetTickCount four times under the deterministic
clock. The original palette trial stopped at KERNEL #24 UnlockSegment
at S1:0063. The segment lock work below carries that call through to return.

**Isolated lifetime test.** The [private test](../../tests/AfterDarker.Tests/LocalLibraries/SharedLibraryTests.cs)
resumes from the CreatePalette instruction through the return to S1:0047.
AD_RSRC reports success with AX=0 for its palette builder. DS:007A holds
the returned HPALETTE and DS:007C holds 256. The original input pointer
is now unmapped. All 256 entries are readable in the independent GDI
object and the 512-byte allocation remains live. A separate call from
S1:007F into S2:3C74 invokes the original cleanup. DeleteObject retires
the palette, GlobalFree releases the other allocation and the helper
clears its eight bytes of state. This is a focused cleanup test. It
does not establish a complete startup or WEP.

## Automatic data segment locks

The [ordinary Win16 services](../win16-implementations.md#automatic-data-segment-locks)
now track the initial LocalInit lock per DGROUP. The pinned Open Watcom
`win16.h` lines 955–956 expand LockData and UnlockData to the segment
calls with FFFFh. The [private session test](../../tests/AfterDarker.Tests/LocalLibraries/SharedLibraryTests.cs)
observed these two sequences. Counts are our model. The call sites,
arguments and AX results are guest trace observations.

| Image | Call site | Operation | Modeled count | AX on resume |
| --- | --- | --- | --- | --- |
| AD_RSRC | S1:0121 | LocalInit(0048h, 0, 1024) | 0 → 1 | 0001 |
| AD_RSRC | S1:0063 | UnlockSegment(-1) | 1 → 0 | 0000 |
| AQUA | S1:0011 | LocalInit(0020h, 0, 1024) | 0 → 1 | 0001 |
| AQUA | S1:001D | LockSegment(-1) | 1 → 2 | 0020 |
| AQUA | S3:001E | UnlockSegment(-1) | 2 → 1 | 0001 |

In AD_RSRC, S1:0068 sets AX=1 after releasing the last lock. WIN87EM,
AD_RSRC and AQUA each returned AX=1 with their expected DS and restored
stack. We have not observed when AQUA releases its remaining lock.

## Aquatic Realm reaches INITIALIZE

The diagnostic profile supplies 24-bit color, square pixels, 96 DPI
and the earlier trial's controls 10/2/1/0. These are probe inputs.
The session checks AQUA's own saved instance at DS:0A01 (S3:0026).
PREINITIALIZE stores the HDC at 09FF and the system and module pointers
at 09F7 and 09FB. After checking the host version and the 42h/48h words,
S3:0451 writes 1 to DS:00B6. That word passes the compatibility check.
PREINITIALIZE itself returns AX=0.

During INITIALIZE, S2:0182 requests GlobalAlloc(0042h, 1,053,624).
The request is identical at 320×240, 640×480 and 800×600. S2:0071
stores 19 at DS:0060. S2:00C4–0172 uses that value and the bit depth
from AD_SYSTEM+0Ah. With 24 bits per pixel the arithmetic reduces to

```text
n = 19 × 4 × 64 × 64
bytes = (12,288 + 5,320 + n) × 3 + n / 8 + 28,000 = 1,053,624
```

The calculation does not establish what the individual terms represent.
With the old single-segment limit, the allocator returned zero. The guest
took the S2:018B branch, allocated and locked 1,024 bytes, then pushed
FFFFh twice and stopped at KERNEL #25 GlobalCompact at S2:01BA.

## Multi-segment allocation

**Observed in the linked session.** At all three resolutions the same
request now gets one movable handle for 16 full segments and a final
5,048-byte segment. AQUA immediately passes the returned handle to
GlobalFree at S2:0193. The call succeeds and execution resumes at S2:0198.
The original code skips GlobalCompact, enters AD_RSRC #34 at helper
S2:0F5A and returns to AQUA S3:00F8.

**Interpretation and limits.** The immediate free corroborates the
[earlier capacity-check hypothesis](after-penrose.md#aquatic-realm-and-the-shared-library).
This guest never locks the big handle on that path. The separate
[allocator tests](../win16-implementations.md#one-handle-across-multiple-segments)
exercise actual cross-selector access and bounds.

## Display checks and palette preferences

**Observed in the linked session.** AQUA calls GDI #80 twice on HDC 0103h.
At S3:0693 it asks for HORZRES (8). S3:069C compares AX with AD_MODULE+2.
At S3:06AA it asks for VERTRES (10) and compares AX with AD_MODULE+4.
The [private test](../../tests/AfterDarker.Tests/LocalLibraries/SharedLibraryTests.cs)
checks the return sites S3:0698 and S3:06AF and the success branch
at S3:06B9 (`MOV AX,1`) at 320×240, 640×480 and 800×600.

**Host choice.** [GetDeviceCaps](../win16-implementations.md#display-capabilities)
reports the dimensions of the guest surface. They agree with the drawing
area Aquatic Realm receives in its module record. The linked session also
reaches BITSPIXEL, PLANES and TECHNOLOGY below.

**Preference request.** Execution enters AD_RSRC #56. At S2:17D6 the DLL calls
KERNEL #128 [GetPrivateProfileString](https://www.pcjs.org/documents/books/mspl13/win/w3sdkr1/#:~:text=GetPrivateProfileString%28lpApplicationName).
The traced pushes and the pinned helper's data segment give the following call.

```c
GetPrivateProfileString("Palette", "VerticalRetrace", "1",
                        buffer, 70, "AD_PREFS.INI");
```

The string offsets in DS are 009Dh, 00A5h, 00B5h and 00B7h, in order.
The output buffer starts at SS:BP−54h.

## Vertical retrace and the screen DC

**Observed in the linked session.** At all three dimensions the
[guest profile service](../win16-implementations.md#private-profile-strings)
copies the default `"1"` and its NUL into the stack buffer. AX is the
length 1. RETF 22 resumes at S2:17DB. The DLL passes the buffer, the
`%d` format at DS:00C4 and a local word to its own routine at S1:0629.
It tests the parsed word at S2:17F1, takes the nonzero path, stores 1 at
DS:008A and returns AX=1 from #56. The two AX results have different
meanings. The first counts characters. The second reports a Boolean.

The helper then queries BITSPIXEL and PLANES on HDC 0103h. Its IMUL at
S2:13CA produces 24 × 1 = 24. The helper allocates and locks 16 bytes
and then 2 bytes. At S2:3230 it pushes a zero HWND. S2:3232 calls
[USER #66 GetDC](https://github.com/wine-mirror/wine/blob/wine-10.0/dlls/user.exe16/user.exe16.spec#L64-L66).
The [screen DC](../win16-implementations.md#common-screen-dcs) returned in
AX is 0680h in this run. The helper repeats the depth calculation on that
handle and gets 24. USER #68 ReleaseDC(0, 0680h) at S2:3279 returns 1
and resumes at S2:327E. The permanent display handle 0103h remains usable.

**Hardware evidence.** S2:35F9 and S2:3609 poll port 03DAh until bit 3
is set and clear respectively. This is the vertical retrace field in
[IBM's VGA Input Status Register 1](https://www.ardent-tool.com/video/IBM_VGA_XGA_Technical_Reference_Manual_May92.pdf#page=63).
Neither loop ran during the traced INITIALIZE. The wrappers at S2:3581
and S2:35A1 first compare the result of S2:3222 with 8. We have yet to
establish whether Aquatic Realm will wait on this port or how its saved
preference affects these routines.

## Resource table and stock palette

**Observed in the linked session.** After releasing the screen DC,
AD_RSRC calls FindResource, LoadResource, FindResource and LockResource
on Aquatic Realm's 4,752-byte `RESINFO/resinfotable`. The helper unlocks
the handle at S2:0747. A TECHNOLOGY query on the original display HDC
returns DT_RASDISPLAY at S2:33A9. AQUA calls FreeResource and resumes
at S3:01C2 with AX=0. The four small helper allocations are also freed.
The [private tests](../../tests/AfterDarker.Tests/LocalLibraries/SharedLibraryTests.cs)
cover both this sequence and a separate byte-for-byte resource check.

**Execution budget.** The default 50,000 instruction visits stopped this
run in the helper's string comparison at S1:0591, called from S2:062F.
Raising only the private Aquatic Realm profile to 200,000 lets the search
finish. Before stock palette support, all three sizes logged 114,513
INITIALIZE instructions. Gateway visits also count against the
budget and do not produce instruction lines.

**Stock lookup.** CreateCompatibleDC(0103h) returns a memory DC at S2:2641.
S2:27E8 pushes 15 and S2:27EA calls GDI #87 GetStockObject. The pinned
Open Watcom `win16.h` line 1186 identifies 15 as DEFAULT_PALETTE.
The [stock palette](https://www.pcjs.org/documents/books/mspl13/win/w3sdkr1/#:~:text=DEFAULT_PALETTE%20Default%20color%20palette)
needs a stable identity separate from guest-created palettes.

## Palette selection and the sea floor key

**Observed in the linked session.** At 320×240, 640×480 and 800×600,
AD_RSRC creates two compatible memory DCs. Both times it calls
[SelectPalette](../win16-implementations.md#palette-selection) at S2:27FE
on the source display DC (0103h). The previous palette is already the
requested stock handle (0208h). The equality branch at S2:280B skips
RealizePalette at S2:281A both times. AQUA creates a 76×70 compatible
bitmap at S2:025F and selects it into the second memory DC at S2:0276.
This allocates a drawing surface. It tells us nothing yet about its contents.

Before C calling convention support, all three runs reopened RESINFO and
stopped after 115,662 traced INITIALIZE
instructions at AD_RSRC S2:05D6, [USER #420 _wsprintf](https://github.com/wine-mirror/wine/blob/wine-10.0/dlls/user.exe16/user.exe16.spec#L389).
The stopped stack gives the following call.

```text
SP+00  0040:05DB  far return
SP+04  0060:0F6E  destination
SP+08  0048:006E  "%u"
SP+0C  02BC       700
```

The [Windows 3.0 SDK](https://www.pcjs.org/documents/books/mspl13/win/w3sdkr1/#:~:text=wsprintf%20uses%20the%20C%20calling%20convention)
and pinned Open Watcom `win16.h` line 4686 describe a variable-argument
C call. The caller's next instruction is `ADD SP, 0Ah`. Our gateway must
return with plain `RETF` here. Popping the two far pointers and word in
the gateway too would advance the stack ten bytes too far.

**Artifact evidence and inference.** The sea floor section of AQUA's
RESINFO table maps key `700` to different image IDs by display depth.
At the advertised 24 bits, the 8–32 row names ID 1900, a 192×64 four-bit
image. The [subsequent linked run](#the-sea-floor-bitmap) confirms the
predicted lookup.

### Isolated bitmap lookup

AQUA's NE directory lists 193 images under custom type 7006h, aliased to
`DIB`, with no standard RT_BITMAP entries. Each payload begins with a
14-byte BMP file header. See the [two resource layouts](../ne-bitmap-resources.md#aquatic-realms-custom-dib-resources).

The [private probe](../../tests/AfterDarker.Tests/LocalLibraries/SharedLibraryTests.cs)
supplies each numeric ID directly to the original AD_RSRC routine at
S2:1E58. The DLL calls FindResource with AQUA's instance and its own
`"DIB"` string, then LoadResource and LockResource. At S2:1EBD it checks
the first word for 4D42h (`BM`), then adds 14 to the offset at S2:1ECF.
At S2:1ED8 the test stops the guest, passes the resulting DIB to our existing
decoder, and balances the lock and load. All 193 decode, including 115
one-bit and 78 four-bit images. This bypasses normal image selection and
stops before further guest processing. INITIALIZE completion, rendering
and shutdown remain unproven.

## The sea floor bitmap

**Observed in ordinary INITIALIZE.** The [linked tests](../../tests/AfterDarker.Tests/LocalLibraries/SharedLibraryTests.cs)
at 320×240, 640×480 and 800×600 now pass the first [wsprintf](../win16-implementations.md#wsprintf).
At S2:05DB AX=3 and SP=0C7Ah, four bytes above the gateway entry.
The guest executes `ADD SP, 0Ah` and reaches S2:05DE with SP=0C84h.
It locks RESINFO, scans the table, then issues the following calls.

| AD_RSRC site | Observed result |
| --- | --- |
| S2:1E93 | FindResource uses AQUA's instance, numeric ID 076Ch (1900) and the DLL's `DIB` name. |
| S2:1E99 and S2:1EA8 | LoadResource and LockResource succeed. |
| S2:1EF2 and S2:1F95 | GlobalAlloc requests 108 bytes for metadata and 6,145 for pixel storage. |
| S2:1FFA and S2:2000 | The helper unlocks the source and FreeResource succeeds. |
| S2:0DCB and S2:0DF5 | CreateCompatibleBitmap allocates a 192×64 surface and SelectObject installs it in the first memory DC. |
| S2:18AB | Export #58 reaches [GDI #7 SetStretchBltMode](https://github.com/wine-mirror/wine/blob/wine-10.0/dlls/gdi.exe16/gdi.exe16.spec#L7). |

**Earlier stopped-memory check.** At S2:18AB, the output buffer
contained `700` followed by NUL. The header block began with the pixel
handle and a zero color-usage word. Its remaining 104 bytes and the first
6,144 bytes in the pixel block matched [DIB #1900](../ne-bitmap-resources.md#aquatic-realms-custom-dib-resources)
at offsets 14 and 118 respectively, at all three sizes.

**Execution budget.** The 200,000-visit cap stopped all three runs at
S2:070F, which advances a pointer while scanning for NUL or `$`.
The private probe was raised to 300,000 visits for this step. The old stop at S2:18AB
logged 234,456 INITIALIZE instructions. Production limits are unchanged.

## The first StretchDIBits request

**Observed in the linked session.** At all three sizes,
[SetStretchBltMode](../win16-implementations.md#bitmap-stretch-mode)
on memory DC 0600h exchanges BLACKONWHITE (1) for COLORONCOLOR (3).
AX=1 on return to S2:18B0. Two GlobalLock calls return addresses for the
metadata and packed pixels. AD_RSRC calls [GDI #439 StretchDIBits](https://github.com/wine-mirror/wine/blob/wine-10.0/dlls/gdi.exe16/gdi.exe16.spec#L295)
at S2:192C after 234,496 INITIALIZE instruction lines.

The [linked test](../../tests/AfterDarker.Tests/LocalLibraries/SharedLibraryTests.cs)
checks the 32 argument bytes in Pascal order using the signature
in pinned Open Watcom `win16.h` line 2383. The saved return is S2:1931.

| Argument | Observed value |
| --- | --- |
| Destination | HDC 0600h with the 192×64 offscreen bitmap selected |
| Destination and source rectangles | Both start at (0, 0) with width 192 and height 64 |
| Packed pixel pointer | 0168:0000, 64 rows of 96 bytes |
| BITMAPINFO pointer | 0160:0004, past the helper's handle and usage word |
| Color usage | DIB_RGB_COLORS (0) |
| Raster operation | SRCCOPY (00CC0020h) |

The enclosing helper received zero source extents. Its nonzero raster
operation at S2:18E5 led it to copy the destination extents into SI and
DI at S2:18F4 and S2:18F7. That explains why this particular call needs
no resizing. Before implementing the transfer, the probe stopped at
this call and verified all 104 bytes of bitmap information and 6,144
packed bytes against DIB #1900. The guest now frees these blocks before
the next stop, so the test verifies the resulting pixels instead.

## The sea floor on the guest display

**Observed in original code.** [StretchDIBits](../win16-implementations.md#stretchdibits)
returned 64 scanlines in AX at AD_RSRC S2:1931. The helper unlocked and
freed the two temporary blocks, then deselected the bitmap. AQUA cleared
the guest display to black, selected the bitmap back into memory DC 0600h
and called BitBlt in a loop at AQUA S2:0B7E. Each call requests all 192×64
pixels with SRCCOPY at Y = display height − 64. The destination bounds
clip the last tile.

| Guest display | Y | BitBlt calls | Visible columns of last tile | INITIALIZE trace lines |
| --- | ---: | ---: | ---: | ---: |
| 320×240 | 176 | 2 | 128 | 235,048 |
| 640×480 | 416 | 4 | 64 | 235,096 |
| 800×600 | 536 | 5 | 32 | 235,120 |

**Pixel proof.** The [private test](../../tests/AfterDarker.Tests/LocalLibraries/SharedLibraryTests.cs)
independently reads the high and low nibbles in the bottom-up rows of
[resource 1900](../ne-bitmap-resources.md#aquatic-realms-custom-dib-resources).
It compares every RGB triplet in the selected bitmap to the corresponding
palette entry, then checks every displayed tile, the clipped edge and
the black area between the status line and the tiles. `AFTER_DARKER_AQUA_CAPTURE` optionally names a
private output directory for PNGs from the stopped guest display.
These are initialization captures. The player still requires a successful
lifecycle before it can publish any frames.

## The spawning message

**Observed in original code.** AQUA selects cyan on black, then calls
[SetTextAlign and GetTextExtent](../win16-implementations.md#text-layout).
The same sequence runs at 320×240, 640×480 and 800×600.

| AQUA site | Result |
| --- | --- |
| S2:0BE7 | `SetTextAlign(0103h, 0)` returns the previous flags, zero, at S2:0BEC. |
| S2:0BFF | `GetTextExtent(0103h, DS:0428, 56)` returns DX:AX = 000E:0188 at S2:0C04. |
| S2:0C26 | `CreateCompatibleBitmap(0103h, 392, 14)` returns 0502h. AQUA selects it into 0600h in place of the sea floor. |
| S2:0C6A | BitBlt copies from display 0103h to memory DC 0600h, saving the rectangle beneath the message. |
| S2:0CB5 | After clearing that rectangle, TextOut writes the same 56 bytes to the display at (0, 0). AQUA reselects the sea floor and restores the colors. |

**Host adaptation.** The guest provides the text, position, length and colors.
Our 7×14 cells give 392×14, so the 320-pixel display clips the last 72
columns. The test checks the cyan glyphs, spaces and black background.
There is no wrapping. The backup uses the full extent at all three sizes.

**What the images contain.** The [private probes](../../tests/AfterDarker.Tests/LocalLibraries/SharedLibraryTests.cs)
check the root RESINFO rows independently of observing the actual
FindResource and StretchDIBits calls. Separate runs stop immediately after
each sprite transfer, while the memory DC still has the bitmap selected.
The copied pixels match the decoded DIB from the module. The names below
are those of the table sections. The depth range `*8-32` describes the
target display. Each source image stores just one or four bits per pixel.

| Section | Key → resource | Stored image | Observation |
| --- | --- | --- | --- |
| sea floor | 700 → 1900 | 192×64, 4 bpp | Tiled on the display. |
| 256 fish set 1 | 100 → 1000 | 64×64, 4 bpp | Plant in memory, 64 rows copied. |
| 256 fish set 2 | 200 → 1100 | 64×64, 4 bpp | Second pose of the plant, 64 rows copied. |
| 256 mask set 1 | 300 → 700 | 64×64, 1 bpp | First monochrome target. [Transfer now verified](#the-monochrome-masks). |

**Mask evidence and inference.** In the files, every nonblack pixel in
1000 lies inside the black region of mask 700. That region also contains
32 black sprite pixels. The same holds for 1100 and mask 800. This is
consistent with separate coverage and color, where a black color key
would lose detail. The guest has yet to apply a mask. The longer run below
also verifies both masks in guest memory.

**Static code evidence.** AQUA S2:1A35 calls GDI #34 with 008800C6h
(SRCAND), S2:1A48 calls SelectObject and S2:1A75 calls GDI #34 with
00EE0086h (SRCPAINT). The same operation pairs occur at 1AD0/1B10,
1B89/1BC9 and 1C24/1C64. These [existing raster operations](../../src/AfterDarker.Core/Rendering/PixelSurface.Blit.cs)
are consistent with `(background & mask) | sprite`. A white mask preserves
the background where the sprite is zero. A black mask clears the old
pixel so even a black sprite pixel can replace it. The guest has yet
to execute these calls in our run. Trace the selected handles and colors
before treating the source roles as observed.

The optional capture directory distinguishes
`spawning-*` display images and `sprite-*` memory DC images from
`resource-mask-*` images decoded directly from the files.

**Original allocation stop.** AD_RSRC obtains a screen DC and creates a fresh memory
DC at S2:183F. It passes that DC straight to GDI #51 at S2:1851.
The stopped Pascal frame reads `CreateCompatibleBitmap(0602h, 64, 64)`
with return S2:1856. The [GDI default selection rule](https://learn.microsoft.com/en-us/windows/win32/api/wingdi/nf-wingdi-createcompatiblebitmap#remarks)
explains the choice of a memory DC with its stock monochrome bitmap.
The former color-only allocator rejected this case. The [next run](#the-monochrome-masks)
uses the newly supported one-bit target.

The 300,000-visit limit stopped in resource lookup. Raising only this
diagnostic profile to 500,000 visits produced 398,866, 398,914 and 398,938
INITIALIZE instruction trace lines in ascending display-size order. No
completed INITIALIZE, visible sprite, animation or shutdown is proven.

**Potential reuse.** A scan of NE import relocations across the 65
[Windows 98 module files](windows98-collection-inventory.md#module-census)
found 40 direct imports of GDI #346 (29 AD20, 5 AD30, 6 MAD), five of
GDI #91 (AQUA, BADDOG, DOSSHELL, MESSAGES, WMORPH) and 11 clients of
AD_RSRC (5 AD20, 6 MAD), counting each file once per service. Only
execution shows which paths a given module takes. See also the
[shared export comparison](after-penrose.md#aquatic-realm-and-the-shared-library).

**Sound evidence.** The pinned AQUA image contains the name `BlubSound`,
one RIFF/WAVE resource (numeric type 3000, ID 1) and AD_SND imports for
loading and playing sound. These are artifact facts. We have yet to
observe playback or establish the exact trigger for that sound.

## The monochrome masks

**Observed in original code.** AD_RSRC uses a temporary memory DC as a
format reference. It never uses that DC to draw the mask.

| Return site in AD_RSRC | Guest action |
| --- | --- |
| S2:1844 | CreateCompatibleDC returns 0602h with the stock bitmap selected. |
| S2:1856 | CreateCompatibleBitmap(0602h, 64, 64) returns 0505h. |
| S2:1865 and S2:186F | ReleaseDC releases the borrowed display DC. DeleteDC deletes 0602h. |
| S2:0DFA | SelectObject(0600h, 0505h) replaces the sea floor bitmap. |
| S2:1931 | StretchDIBits copies the first one-bit mask and returns 64 rows. |
| S2:0ED3 | SelectObject restores the sea floor. The mask survives deselection. |

**Pixel proof.** The [private tests](../../tests/AfterDarker.Tests/LocalLibraries/SharedLibraryTests.cs)
keep the instruction trace through the first mask. A longer import trace
associates each numeric FindResource lookup with the bitmap selected
at StretchDIBits. After the next fault, all 73 distinct owned bitmaps
still exist. Their RGB bytes match decoding the source files in the
root catalog at all three sizes. This compares the guest's selected
IDs, handles, transfers and storage with direct decoding. The paths
share a DIB decoder. The [native GDI test](../../tests/AfterDarker.Tests/Conformance/MonochromeBitmapGatewayTests.cs)
independently checks both one-bit palette orders.

The sequence is 1900 followed by 18 groups. For each index `i` from
0 through 17, the helper transfers `1000+i` and `1100+i` (4-bit colors)
then `700+i` and `800+i` (1-bit masks). The first pair shows plants and
later pairs include fish, a crab and bubbles. The 640×480 run optionally
writes `offscreen-<resource>.png` captures into `AFTER_DARKER_AQUA_CAPTURE`.
These images come from guest bitmap handles. No sprite has been shown on
the display yet.

| Guest size | Completed imports since startup | Verified transfers | Next request |
| --- | ---: | ---: | --- |
| 320×240 | 5,027 | 73 | GDI #48 |
| 640×480 | 5,029 | 73 | GDI #48 |
| 800×600 | 5,030 | 73 | GDI #48 |

**Execution guards.** The 4,096 service-exit budget stopped loading after
59 or 60 transfers. A repeat at 800×600 with more exits hit the five-second
native time budget after transfer 72. This intermediate run allowed
7,500,000 instruction visits per invocation. Its INITIALIZE call used
6,144 service exits and ten seconds of accumulated native time.
[The full initialization run](#mirrored-sprites-and-swimming-fish) below allows more exits and time. The one-second native slice limit remains.
The shorter instruction trace still uses 500,000 visits.

**First explicit allocation.** AQUA reads the first color bitmap via GetObject, creates a
64×64 color bitmap against the display, then reads mask 0505h at S2:048C.
The 14-byte BITMAP16 in DS:09B8 reports a 64×64 image, eight bytes per
row, one plane and one bit per pixel. GDI #48 at S2:04A5 asks for
`CreateBitmap(64, 64, 1, 1, NULL)` with return S2:04AA. The 12-byte
Pascal frame matches the pinned Watcom `win16.h` declaration. The format
is explicit this time. The next run completes both requests.

## Working bitmaps and the first pixel read

**Observed in original code.** AQUA allocates a working color bitmap and a
working one-bit bitmap for each of the first two poses. These are four
separate guest handles. [GDI #48](../win16-implementations.md#createbitmap)
returns an empty mask in AX and consumes 12 argument bytes each time.

| Source pose | Color → working color | Mask → working mask | AQUA resumes after GDI #48 |
| --- | --- | --- | --- |
| 1000 | 0503h → 054Bh | 0505h → 054Ch | S2:04AA |
| 1100 | 0504h → 054Dh | 0506h → 054Eh | S2:0510 |

AD_RSRC #141 compares the storage requirements of 054Bh and 0503h,
allocates two movable blocks of 12,288 bytes each and locks both.
At S2:4537 it calls [GDI #74 GetBitmapBits](https://github.com/wine-mirror/wine/blob/wine-10.0/dlls/gdi.exe16/gdi.exe16.spec#L74).
The stopped Pascal frame contains `0503h, 0000h, 3000h, 0138h, 0000h`.
The pinned Watcom `win16.h` declares `GetBitmapBits(HBITMAP, LONG, void FAR *)`.
The request is to read `64 × 64 × 3` bytes of the first plant image
into the second locked block at 0138:0000. The return site is S2:453C.

The [private probe](../../tests/AfterDarker.Tests/LocalLibraries/SharedLibraryTests.cs)
reached this earlier stop after 5,039, 5,041 and 5,042 completed imports at
320×240, 640×480 and 800×600 respectively. All 73 loaded images still
match their decoded resources and the four new targets remain blank.
The 640×480 display capture is identical to the earlier spawning screen.

**Static evidence and inference.** AQUA S2:0528, 053F, 0556 and 056D
link to AD_RSRC #141, passing the two color pairs and then their masks.
The helper's row routine at S2:4300 dispatches through the depth table
at S2:443C. For 24 bits it starts at the last pixel of the row.
At S2:4407, MOVSW and MOVSB advance source and destination by three
bytes, then SUB SI,6 makes the net source step −3. This reverses pixels
horizontally while preserving channel order. The outer loop advances
both buffers by one scanline. A [GDI #106 SetBitmapBits](https://github.com/wine-mirror/wine/blob/wine-10.0/dlls/gdi.exe16/gdi.exe16.spec#L106)
call at S2:45D5 follows that loop.

## Mirrored sprites and swimming fish

**Observed in the original code.** The [private Aquatic Realm test](../../tests/AfterDarker.Tests/LocalLibraries/SharedLibraryTests.cs)
runs the pinned AQUA.AD with AD_RSRC.DLL and WIN87EM.DLL under the
deterministic clock. [GetBitmapBits and SetBitmapBits](../win16-implementations.md#bitmap-bits)
give the original helper access to the device bytes. The first read
returns 12,288 bytes to AD_RSRC S2:453C. The helper reverses each row
and writes 12,288 bytes from 0130:0000 into 054Bh, resuming at S2:45DA.
All 72 read/write pairs return the full byte count. No host drawing
routine special-cases these sprites.

```text
AQUA loads 73 source images
├── 1 sea floor, tiled
└── 18 sprite groups × 2 poses × (1 color image + 1 mask)
    └── AD_RSRC #141 produces 36 reflected images and 36 reflected masks
```

The test associates each StretchDIBits target with its source resource ID.
It follows each handle through the two bitmap calls. All 73 originals
match the decoded DIBs. All 72 new targets match an independent left-right
reflection of those DIBs, including the one-bit masks. All 145 handles
are distinct. These comparisons run after INITIALIZE at each resolution.

**Execution guards.** Only the private profile's INITIALIZE opts into
8,192 service exits and 15 seconds of accumulated native time. The profile
keeps 7,500,000 instruction visits per invocation and the one-second native
slice. Totals below include startup through INITIALIZE. The instruction
limit applies separately to each invocation. BLANK and every DRAWFRAME
completed with the ordinary profile budgets.

| Size | Imports through INITIALIZE | Instructions through INITIALIZE | Draws in regression test |
| --- | ---: | ---: | ---: |
| 320×240 | 6,984 | 6,858,551 | 120 |
| 640×480 | 6,917 | 6,857,136 | 600 |
| 800×600 | 6,968 | 6,858,171 | 120 |

AQUA returned AX=0 from INITIALIZE with zero outstanding locks but
the original three-interrupt expectation rejected the run. Seven INT 21h
calls follow dependency startup. In order these are the DOS version check,
vector read 3502h, vector writes 2502h, 2575h and 253Eh, then the date and
time calls. The four vector services match the separate [WIN87EM trial](#original-win87em).
The diagnostic profile expects seven and the test checks their sequence.

**Screen evidence.** At 640×480 a 64×64 region of the actual display
matches the right-facing striped fish byte for byte in three frames.
Coordinates are the top left of the complete resource rectangle.

| DRAWFRAME | Position | Reflected source ID |
| ---: | --- | ---: |
| 300 | (147, 198) | 1117 |
| 400 | (199, 163) | 1017 |
| 600 | (349, 98) | 1117 |

A separate local 1,800-draw run at 640×480 sampled every third draw
from 300 to 897 for a private 200-frame replay. All decoded GIF frames
matched the guest RGB captures. Its 20 fps presentation is a preview
choice. Neither live timing nor original Windows visual fidelity is proven.

**Original diagnostic shutdown boundary.** CLOSE, AQUA WEP, AD_RSRC WEP and WIN87EM WEP all
return. The GDI, resource and local heap checks pass. Four startup
allocations survive the last WEP. The diagnostic test matches successful
GlobalAlloc calls against successful GlobalFree calls in order, including
handle reuse. The normal zero-live-block assertion still faults the session.

| Startup | Return from GlobalAlloc | Flags | Bytes | Observed use |
| --- | --- | --- | ---: | --- |
| AD_RSRC | S1:02AE | 2042h | 81 | GetModuleFileName buffer |
| AQUA | S1:037A | 2002h | 2 | Following GetDOSEnvironment |
| AQUA | S1:03B8 | 2042h | 20 | Startup storage |
| AQUA | S1:037A | 2002h | 81 | GetModuleFileName buffer |

At every 300th draw through 1,800, the global heap reported 742 allocations,
737 frees, five blocks, 696 bytes and zero wires. AD_RSRC WEP freed the
512-byte palette block. That leaves 742 allocations and 738 frees, or
184 bytes. There was no per-frame global heap growth in this run.

## The 184 bytes

**Historical rule.** Matt Pietrek's [Windows Internals, global heap ownership](https://www.bitsavers.org/pdf/microsoft/windows_3.1/Pietrek_-_Windows_Internals_1993.pdf#page=127)
describes the distinction. Ordinary allocations belong to the current task.
GMEM_SHARE assigns ownership to the module containing the code that called
GlobalAlloc. A library can still use that memory during WEP. The loader
reclaims what remains at unload.

**Implementation.** The [saved far return address](../win16-implementations.md#module-owned-global-memory)
gives us the allocating code selector. Each image has its own nonoverlapping
set of selectors. The runtime retires only that image's remaining shared
blocks after its WEP succeeds. There is no exception keyed to a filename,
handle, allocation size or expected leak count.

**Execution evidence.** The private tests reconstruct allocations and frees
from the original imports independently of the heap counters. All four
outstanding allocations above have bit 2000h. Three belong to AQUA
(103 bytes), one to AD_RSRC (81 bytes). At all three tested resolutions
742 allocations balanced with 738 explicit frees and four loader releases.
The final heap had no blocks, bytes or wires. CLOSE returned zero, then
AQUA, AD_RSRC and WIN87EM each returned one from WEP. The normal leak
checks remain active.

**Playback.** The [Aquatic Realm profile](../../src/AfterDarker.Runtime/Modules/AquaticRealmProfile.cs)
uses the tested controls `[10, 2, 1, 0]`, color, silent sound services and
a 320×240 to 800×600 surface. AD_RSRC has imports for other clients.
Unused unknown imports still fail symbolically if called. The host copies
AQUA's own loading image immediately after TextOut resumes at S2:0CBA in
INITIALIZE. A stop during that image waits for a valid guest call boundary
and runs normal cleanup, as verified by the private player test.

In a three-minute 640×480 live-clock run the loading image arrived after
1.66 seconds, followed by the initial aquarium at 8.45 seconds. The last
sample showed 4,897 DRAWFRAME calls and 682 image changes. These times
depend on the host. The standalone WPF check presented 30 images, then
three after restart. [Ocuvera acceptance](../ocuvera-integration.md#aquatic-realm)
uses the same loader, guest libraries, frame mailbox and shutdown path.

## Aquatic Realm calls through a table

### What the library provides

The [recovered Windows 2.0 manual and 3.0 SDK](after-dark-sdk.md) and local
`ADMODULE.SDK` provided no AD_RSRC header, import library or ordinal reference
in the material searched. Even the description “Graphics Module Library”
appears in the SDK sample `BLANKER.DEF`. The evidence for a shared graphics
and resource library comes from what the code does. We have no account of
Berkeley Systems' original design decisions.

The four selected AD20 modules directly import 59 distinct AD_RSRC ordinals
between them, with 29 common to all four. Some really are small. For example,
#74 saves a far pointer to caller-owned state. #9 reads a word at offset
`+0x13` through that pointer and #10 writes the same field. Replacing one of
these with a host function would require preserving that shared state.

### December 24 diagnostic trace

With the [same Aquatic Realm and DLL hashes and startup assumptions](after-penrose.md#diagnostic-assumptions-and-provenance),
the control run stopped at #34. Linking that export to the original code
advanced INITIALIZE to the caller's first `GetDeviceCaps`. The extended run
followed these steps in one guest.

1. Aquatic Realm passed stack storage at `0038:0CD2` and the name `colors` to
   #34 (helper S2:0F5A). It returned the same pointer in DX:AX. The name was
   present at +0x10A and a far pointer to a function table at +0x170.
   The DLL's plain RETF removed four return bytes. Aquatic Realm then removed
   14 argument bytes at S3:00F8. Our usual Pascal gateway would clean up twice.
2. The caller queried screen width and height. Original #56 asked
   `GetPrivateProfileString` for `[Palette] VerticalRetrace` in `AD_PREFS.INI`,
   passing a default of `1`. We supplied that default in the probe.
3. After #4, #5, #9 and three calls to #13, Aquatic Realm itself called
   through the table at S3:0754. Slot +4 led to #36 (helper S2:1021) with
   the same object pointer. **Aquatic Realm has no direct import of #36.**
   This resembles a constructor and virtual method dispatch. Those are
   interpretations of the layout, not recovered source declarations.
4. #36 called S2:04FA, which requested
   `FindResource(0x0020, "resinfotable", "RESINFO")`.
   The instance belongs to Aquatic Realm even though the DLL
   issued the call. The probe evaluated our existing service, observed a zero
   handle and stopped before returning to the guest.

The [NE catalog](../../src/AfterDarker.Core/Ne/NeResourceCatalog.cs) already
resolves the two names using each module's aliases. At the time of this first
trace the [Win16 service](../../src/AfterDarker.Core/Win16/Win16Api.Resources.cs)
admitted only registered RT_RCDATA (type 10). These are catalog
lookups on the [selected files](../milestones/milestone-1.json). Only Aquatic
Realm was traced to this request.

| AD20 module | Direct DLL imports | RESINFO / RESINFOTABLE type and ID | Payload bytes |
| --- | ---: | --- | ---: |
| Aquatic Realm | 34 | 0x7005 / 1 | 4,752 |
| Clocks | 39 | 0x7004 / 1 | 352 |
| Marbles | 49 | 0x7004 / 1 | 96 |
| Globe | 31 | No match | — |

**Follow-up, now tested above.** Resolve names in the requested instance, key resident data
by instance, resolved type and ID, then test load, lock, unlock and release.
Cover equal IDs in different types and images, plus an absent table. Running
the DLL lets it interpret the bytes. The host needs to expose them faithfully.

**Limits.** Private reports are under ignored
`artifacts/ad-rsrc-dispatch-20261224/` (caller, linked, caps, prefs, lookup
and resources). Controls were 10/2/1/0. The extended probe advertised
640×480, 24 bits per pixel and one plane, with a temporary screen DC for
queries. It retained the earlier capacity check and diagnostic WIN87EM
replies and skipped DLL startup. Integrated startup, cleanup and aquarium
frames remain unproven. No production support changed.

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
`Palette`, `VerticalRetrace` and `SwapPalette`. The linked run reads
`VerticalRetrace`. The second lookup at S2:3323 for `SwapPalette` remains
static evidence.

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

The original October inspection covered only INT 21h date/time services
AH=2A/2C. The separate GetTickCount clock can advance per query or track elapsed host time. A clock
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
