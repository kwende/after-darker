# Architecture

## 1. Objective

After Darker should execute the original machine code from selected Win16 After
Dark `.AD` modules and present their drawing through a modern application-owned
surface.

The target is a compatibility *slice*:

```text
16-bit x86
+ NE module loading
+ observed Win16 APIs
+ After Dark lifecycle
+ deterministic GDI-compatible surface
```

It is explicitly not a commitment to emulate all of Windows 3.1.

## 2. Known After Dark host boundary

The recovered After Dark 2.0 Windows SDK describes a DLL-like dispatcher:

```c
int FAR PASCAL Module(int iMessage, HDC hDrawDC, HANDLE hADSystem);
```

The important lifecycle messages are:

```text
INITIALIZE       0
BLANK            1
DRAWFRAME        2
CLOSE            3
MODULESELECTED   5
ABOUT            6
BUTTONMESSAGE    7 through 10
PREINITIALIZE   12
```

The dispatcher stores the supplied HDC and system handle, locks the After Dark
system and module structures, and invokes parameterless module routines such as
`DoInitialize`, `DoDrawFrame`, and `DoClose`.

The initial runtime can avoid module-provided configuration dialogs. It can
construct the system/module records, supply control values directly, and focus
on `PREINITIALIZE`, `INITIALIZE`, `BLANK`, `DRAWFRAME`, and `CLOSE`.

The [Mondrian static path analysis](research/mondrian-static-analysis.md) now
grounds this first target: nine Windows imports and two DOS date/time interrupt
services appear sufficient for its successful startup/drawing/close path.
This is a static scope estimate, not an execution proof. The owner explicitly
prioritizes original-code visuals with fixed options over dialogs or settings
persistence. Supply options in guest records and preserve the guest's drawing
logic; do not build unrelated Windows services in anticipation of other modules.

The owner has chosen **color playback for every screensaver**. Optional grayscale
or monochrome modes do not need implementation, UI or dedicated tests. When they
complicate compatibility, select the color path through module controls and host
display capabilities and document that adaptation. Future contributors may add
grayscale independently. This selects a rendering mode while preserving original
guest-selected RGB values, including intentional black, white and gray content.

## 3. Layered design

For concrete files and a walkthrough of stack/register handling, start with
[the runtime code map](runtime-code-map.md). It distinguishes shared runtime
mechanisms from intentionally self-contained educational lessons.

### 3.1 Artifact inspector

Responsibilities:

- Distinguish installer-compressed `.A$` payloads from executable `.AD`
  modules.
- Validate `MZ` and `NE` headers.
- Enumerate segments, flags, entry bundles, exports, resources, module
  references, imported names and ordinals, and relocation records.
- Produce a stable machine-readable inspection report without executing code.

This layer must not depend on the CPU engine or renderer.

`AfterDarker.Core.Ne.NeReader` now implements the Windows NE inspection subset
described in [tutorial 05](tutorials.md#tutorial-05-read-a-windows-ne-file).
It returns a typed `NeImage`. Segment numbers remain file-level identifiers;
the parser neither assigns selectors nor applies relocations. Raw relocation
records identify imports, but their source chains are not expanded or patched.
Resource records expose identifiers and stored byte ranges without decoding
their contents. `AfterDarkCallPlan` separately combines parsed export addresses
with the external SDK lifecycle contract; that contract is not inferred from NE.

### 3.2 NE loader

Responsibilities:

- Allocate guest storage for NE code and data segments.
- Establish segment descriptors/selectors and limits.
- Initialize automatic data, stack, heap, and module instance state as required.
- Resolve fixed and movable entry points.
- Apply internal relocations and imported-name/ordinal fixups, including chained
  source relocations.
- Load explicitly supported helper NE modules recursively or produce a symbolic
  unsupported dependency error.

An NE segment is not a PE section mapped into a single flat address space. The
guest observes `selector:offset` addresses, and the runtime must preserve the
meaning of code, data, stack, and far-pointer selectors.

Tutorial 06 now implements a deliberately narrow subset in
`AfterDarker.Core.Ne.NeLoadPlan`: externally assigned segment placements,
zero-filled allocation, imported non-additive 16:16 pointer chains, and
recognized shared-data export-prologue patches. It returns prepared byte arrays
and a patch log; it has no CPU dependency. The lesson copies these
arrays into Unicorn, runs the header startup, and calls named exports from
the project-owned Hello42 DLL. A general dependency/instance loader is still
design work. See [the complete execution walkthrough](tutorial-06-load-library.md).

Tutorial 07 extends this same load plan with fixed-segment and entry-ordinal
internal references, plus selector16 and offset16 writes for internal/imported
targets. `PlaceSegments` assigns a deterministic layout; dictionaries resolve
segment numbers and entry ordinals. Each `NePatch` records its source record,
resolved target, saved next link, and before/after bytes; an observer can pause
after every write. `CreateWithImportResolver` separates address resolution from
ABI/handler implementation. The console uses non-callable import placeholders,
whereas tutorial 06 resolves through its handler bindings. Mondrian's five
segments prepare successfully, including 66 relocation writes. Tutorial 07
does not execute them. Additive/byte/32-bit/OS fixups and unsupported DLL modes still fail.
See [the relocation walkthrough](tutorial-07-relocations.md).

Tutorial 08 now executes Mondrian startup and its PREINITIALIZE/INITIALIZE
messages. `SegmentedGuest` owns native execution behind checked guest-memory
operations; shared `Win16Api` methods own the narrow service behavior and
`Win16ApiState` keeps each guest's state separate. Tutorials 06 and 08 both
call these methods. `Win16Imports` supplies import metadata, while `Win16ApiDispatcher` converts
ABI words to typed arguments; the API class contains no emulator/stack handling. The profile
supplies two resident global blocks and an empty environment, with separate
far-call and DOS-interrupt dispatch after the native hooks return. Public
synthetic programs verify those same boundaries. Hash-specific local tests
verify original guest state. Tutorial 09 continues the same guest into drawing.
See [the initialization walkthrough](tutorial-08-mondrian-initialize.md).

### Dynamic guest storage

At installation the GDT has a null entry, 32 static slots and 2,048 initially
empty data slots. Its five pages start at 0x00300000. The NE loader retains
its separate 16-segment file policy. Dynamic slots use disjoint 64 KiB address
ranges starting at 0x01000000. All dynamic slots start unmapped.
The first dynamic selector is 0108h. Static mapping rejects overlap with
either reserved range.

At a stopped import boundary, the [data segment pool](../src/AfterDarker.Runtime/SegmentedGuest.DataSegments.cs)
finds the first consecutive run large enough for the whole request. Each
slot points to one common owner. A single native mapping covers all the
pages. The pool zeroes the slices, writes each inclusive limit and reloads
data registers that still hold a reused selector. The base stays fixed.
Only the first selector can release the run. Freeing checks that no member
is the active stack, clears all its descriptors and removes its host regions.
By default the backing pages are unmapped immediately.
[Marbles](research/marbles.md#board-lifetime) can retain an idle single
page at its existing address. No selector owns it. Both host translation
and guest memory hooks reject accesses through a freed selector.
A new block at that slot gets zeroed bytes and a fresh descriptor.
Larger mappings evict overlapping pages. Growth and acquisition evict
idle pages as needed to keep active and cached mappings together within
16 MiB per guest. Pool capacity
and the byte budget are host policy. Guest loads and stores in this arena have
an additional range check because Unicorn 2.1.3 allowed a read in mapped page
padding past the descriptor limit. Host copies use checked selector translation.
An old numeric selector can identify a new allocation after reuse.

The [Win16 contract](win16-implementations.md#global-allocations) owns the
mapping from handle to guest pointer. Fixed handles equal their first selector.
Movable handles use a distinct guest token. GlobalLock resolves either form
through one registry. GlobalHandle reverses any live member selector back to its
handle. The data segment pool always keeps the bytes in place and never
interprets Win16 flags. All images in one guest share the same heap.
Successful shutdown requires no guest-owned blocks.

`AfterDarker.Runtime.MondrianSession` now owns that persistent execution state
explicitly. Construction loads/maps; `Initialize` executes startup and the two
initialization messages; `Blank` and `DrawFrame` each return to the host while
preserving the guest. The console lessons consume this class library and a WPF
host can reference it directly. `Dispose` releases the engine; CLOSE/WEP and
cancellation remain separate work. The session rejects invalid ordering,
execution after a fault, and access after disposal. See
[the lifetime contract](mondrian-session.md).

Sessions now default to bounded recent diagnostics (256 calls, phases and
interrupts each), with separate saturating 64-bit totals and fixed-key import
counts. The educational bounded lessons explicitly request full recording.
Each `ModuleProfile<TState>.InstructionLimit` bounds one invocation. It
defaults to 50,000 visits. `AfterDarkSession` accepts an explicit override for
diagnostics. `SegmentedGuest` rejects values outside 1–8,000,000 and counts
across all resumes from imports and DOS interrupts. [Penrose](research/penrose-regions.md)
uses the upper bound for bursts of geometry generation. Its 4,096
service exits, three-second native slice and five-second accumulated native
time checks remain independent. Ordinary per-call budgets are unchanged.
[Aquatic Realm](research/ad-rsrc-investigation.md#mirrored-sprites-and-swimming-fish)
opts into 8,192 service exits and 15 seconds of accumulated native time
during INITIALIZE. Marbles permits 8,192 exits per call with the ordinary
five-second execution limit. Both keep the one-second slice limit and
7,500,000 instruction limit. These limits bound guest work independently
of frame pacing. A requested stop lets the active guest call
return before CLOSE and any WEP.

`CopyPixelsTo`
fills host-owned reusable RGB buffers; tutorial capture compares two arrays and
passes a borrowed read-only span to its synchronous PNG sink. This implements
the retention/buffer step without adding clock, scheduling or UI behavior.

### 3.3 CPU engine adapter

The CPU engine owns instruction semantics and register state. After Darker owns
the meaning of the loaded process around it.

Required capabilities include:

- 16-bit x86 instructions used by the target compiler output.
- Protected-mode segment descriptors, bases, limits, and access rules.
- `CS:IP`, `DS`, `ES`, and `SS:SP` behavior.
- Near and far calls/returns.
- Segment overrides.
- Controlled execution hooks or exits.
- Instruction-count and time limits.
- Register and memory inspection and mutation at a host exit.

An engine claiming `16-bit mode` has not satisfied this contract until a probe
demonstrates the protected-mode behaviors above.

Tutorial 03 now demonstrates a narrow subset with Unicorn 2.1.3: nonzero
descriptor bases for two code segments, data, and stack; a same-privilege
16-bit far call and return; and a guest memory write after return. It initializes
Unicorn with `UC_MODE_32` for its protected-mode API behavior, then installs
descriptors with D/B=0 for 16-bit code and stack semantics. This is a lesson-local
setup, not a general CPU adapter. Tutorial 04 additionally demonstrates a code
hook reporting the gateway's linear address, stopping before its first
instruction, and resuming after host-managed return simulation, twice on the
same engine. Limit/access enforcement and segment overrides remain unproven.
See [tutorial 03](tutorials.md#tutorial-03-protected-mode-far-call) and
[tutorial 04](tutorials.md#tutorial-04-host-gateway).

`AfterDarker.Core` now holds the shared descriptor encoder and the narrow far
Pascal word-frame decoder extracted from these lessons. The lesson classes
still contain the guest programs and emulator operations, and return typed
observations to `AfterDarker.Tests`. Unit tests exercise the pure helpers;
conformance tests exercise actual Unicorn execution. This is testable shared
code, not yet a general CPU adapter or Win16 ABI layer. See [testing](testing.md).

### 3.4 Import gateway

The import gateway translates guest calls into typed host operations.

For a call implemented by the host, a relocation such as

```text
module: GDI
target: ordinal for LineTo
source: far-call operand in module code segment
```

resolves to a host-owned synthetic far address.

```text
HOST_GATEWAY_SELECTOR:thunkOffset
```

The selector maps to a reserved linear execution range observed by the CPU
adapter. One gateway exit is associated with an inspectable binding:

```text
ImportBinding
    module name
    imported name and/or ordinal
    guest selector and offset
    calling convention
    parameter layout and byte count
    return-register layout
    host handler identity
```

Runtime flow:

```text
guest executes CALL FAR gateway:offset
    -> CPU performs ordinary far-call stack transition
    -> engine reports execution entering the gateway
    -> engine stops at a controlled boundary
    -> runtime resolves offset to ImportBinding
    -> ABI layer reads arguments from guest SS:SP
    -> host handler executes
    -> ABI layer writes AX or DX:AX and any guest-memory outputs
    -> runtime simulates RETF n for Pascal or RETF for C
    -> guest execution resumes after the original call
```

The gateway range and lookup scheme belong to After Darker. A CPU engine may
provide the code hook or exit facility, but it does not inherently understand
Win16 imports.

Tutorial 04 is an observed, lesson-local prototype of this execution boundary:
`0010:0200` maps to `Tutorial!HostAdd`, which takes two signed 16-bit Pascal
arguments and returns AX. The hook only records the exit and stops; C# decodes
the stack, invokes the handler, and restores CS:IP/SP after `EmuStart` returns.
Two successive calls produce guest stores of `12` and `-2`. That lesson's
service is synthetic; it does not itself resolve NE imports or implement a
Windows API. A general ABI registry remains design work.

Tutorial 06 connects that boundary to three real NE imports through typed
`NeImportBinding` records. GetVersion returns a deterministic DX:AX value;
LocalInit is a checked test double for Hello42's unused heap reservation;
MessageBox is a named failure trap. Host dispatch remains outside the native
hook. This proves imported far-call relocation and return for the fixture,
not a generally usable Windows heap or UI API. The CPU orchestration remains
lesson-local rather than introducing a production adapter prematurely.

### 3.5 Win16 ABI and object model

The compatibility layer must explicitly model:

- Win16 Pascal parameter order and callee stack cleanup.
- [C argument order and caller cleanup](runtime-code-map.md#far-c-calls),
  including checked access to variable arguments for USER #420.
- 16-bit scalar signedness and structure packing.
- 32-bit values returned through `DX:AX` where appropriate.
- Near and far pointers.
- Global/local allocation handles and lock/unlock behavior.
- Guest strings and structures copied through checked selector translation.
- 16-bit handles backed by host objects.

Native pointers must never appear in guest memory. A guest HDC or HPEN is a
small token resolved through a checked host table.

### 3.5.1 Local heap ownership

The shared local heap is now implemented in `Win16LocalHeap`, with named entry
points in `Win16Api`. `LocalInit` establishes the initial NE reservation;
LocalAlloc/Lock/Unlock/Free manage slices of mapped guest memory. Caller DS is
an explicit `Win16CallContext` input, separate from the Pascal arguments.
Fixed handles are near offsets; movable handles resolve through per-guest host
metadata. Ordinary x86 writes touch the backing memory directly through Unicorn.

An original can retain a known fixed buffer until DGROUP unload. After
successful WEP, the runtime can release a single unlocked block identified
by the profile and record it separately from guest frees. Only
[Vertigo](research/vertigo.md#the-last-948-bytes) opts in. Unknown surviving
allocations fail shutdown.

Successful LocalInit also takes one [lock on the enclosing DGROUP](win16-implementations.md#automatic-data-segment-locks).
Win16ApiState stores that count beside each initialized heap. LockSegment
and UnlockSegment operate on the explicit selector or the caller's DS for
FFFFh. Reaching zero leaves the guest mapping and local allocations intact.
These locks may span lifecycle calls independently of resident host borrows.

Lasers, Magic, String Theory and Zot! opt into reserving a full 64-KiB automatic data segment before execution,
allowing allocator growth beyond its initial 1-KiB heap without changing selectors.
The other current profiles retain their prior reservation-sized mappings.
Free coalesces ranges; guest disposal releases native backing. This is a bounded
host allocator with Win16 API behavior, not reconstruction of Windows arena
headers, compaction, callbacks, or segment resizing. See the
[ownership and heap guide](win16-local-heap.md) and [Lasers evidence](research/lasers-execution.md).
Magic's 1,520-byte line history reuses that allocator without a service change;
see [Magic's execution evidence](research/magic-execution.md).
String Theory uses one movable 4,560-byte history; Zot! uses fixed 800-byte
and 1,600-byte bolt arrays which are allocated/freed within each strike.
The same allocator supports both lifetimes without module-specific behavior.

### 3.6 Win16 modules

Built-in host modules are registered by their Win16 names, initially:

```text
KERNEL
GDI
USER
```

Each module exposes an ordinal/name registry. Unsupported imports fail during
load with a report containing the requesting module, library, ordinal/name, and
relocation source.

The supported API surface grows from target-module evidence. It should not be
filled speculatively with incomplete approximations.

### 3.6.1 Keep original Win16 libraries available as a design option

The December 24 decision keeps the choice of implementation in the import
resolver. A module name identifies the dependency. It does not decide who
implements it. Use the same [NE resolver](../src/AfterDarker.Core/Ne/NeLoadPlan.cs)
for a Berkeley helper and a user-supplied Windows library.

- A guest code export resolves to its relocated selector and offset in the
  same guest. The original code performs the return and stack cleanup.
- A host service resolves to a typed gateway entry. Imports of constants or
  data need their actual value or address. Unknown targets fail symbolically.

The [shared library implementation](research/ad-rsrc-investigation.md#shared-library-implementation)
supports explicit, statically linked DLLs. `AfterDarkLibrary` pairs each
eligible original with all its pinned dependency paths after the scan ends.
`ReadForPlayback` rechecks the bytes. `SupportedModules.Open` also checks
the required set for callers supplying their own `GuestLibrary` objects.
Only then does `AfterDarkSession` receive the selected images. The [linker](../src/AfterDarker.Runtime/GuestLinker.cs)
chooses one provider per imported module. A supplied dependency must resolve
every requested code export. Cycles, unused inputs and duplicate identities
fail before execution. All images share a single gateway registry and the
existing managed renderer. Four of the 32 static selector slots belong to
the host. Each image retains the 16-segment preparation limit.

Each dependency gets its own data, optional declared local heap and resource
catalog. The normal case uses automatic DGROUP. The verified [WIN87EM](research/ad-rsrc-investigation.md#original-win87em)
build selects its sole data segment explicitly. Its header requests no automatic
data, heap or shared-data prologues. Both cases use the data selector for
HINSTANCE. A single guest owns global handles, the stack and the drawing state.

The [guest file mapping](../src/AfterDarker.Runtime/GuestModuleFiles.cs)
gives the root and dependencies virtual DOS filenames when mapped. An
instance can query its own filename through KERNEL #49 during startup.
Only the guest-visible name is returned. No host directory is consulted.

The guest has no private INI files. A named [GetPrivateProfileString](win16-implementations.md#private-profile-strings)
lookup normally copies the caller's default. [Globe](research/globe.md) has one
host-provided setting naming an immutable map. Its file operations address
that snapshot and never pass a guest filename to the host filesystem or registry.

Initialize dependencies first. Publish each instance by resident name only
after successful startup. KERNEL #95 LoadLibrary can then return that same
instance to a consumer. Static references pin the images for the session.
[GDI.EXE and USER.EXE](research/marbles.md#compatibility-model) are special
resident guest identities, each backed by one page on first use. FreeLibrary
drops the explicit reference. The host continues to own both system instances.
The gateway cannot start a loader, touch the filesystem or re-enter guest
startup. After the root closes, withdraw each name before its WEP in reverse
order. Once each WEP returns success the loader [reclaims remaining shared
blocks](win16-implementations.md#module-owned-global-memory) allocated by
that image's code. The final heap check still requires zero live blocks.
A fault forbids further calls into guest code. Dynamic-only DLLs,
usage-count based unloading and arbitrary Windows dependencies remain outside
this implementation.

If several savers would require a substantial new Windows subsystem, compare
that work with running the original library and supporting its dependencies.
Use a specific failing call and a matching local binary. Trace initialization,
the call, observable results and cleanup under the existing execution limits.
Count the extra services and shared state the binary requires. In particular,
each handle must have one owner that every consumer understands. Internal calls
within a library can bypass our import resolver. A guest drawing function
cannot assume it understands a device context allocated by our C# service.

Choose any guest dependency explicitly by verified identity in a
[private collection](virtualbox-file-transfer.md#optional-windows-libraries).
Keep the files outside Git and published packages. Their presence alone must
never alter playback. Run guest instructions inside the emulator. No lookup
in the modern host's system directories or native loading is needed.

### 3.7 GDI-compatible surface

After Dark passes an HDC, not a raw framebuffer. The module may create and
select objects and issue stateful drawing operations.

Each DC keeps its underlying guest display separate from its current drawing
target. [GetDeviceCaps](win16-implementations.md#display-capabilities) reports
that display's dimensions and color format even when a memory DC selects a
smaller bitmap. Presentation scaling and mirroring leave these values unchanged.

[GetDC(0)](win16-implementations.md#common-screen-dcs) borrows a fresh DC
over the same display. ReleaseDC retires only that borrow. The guest owns
no desktop windows. The session checks for unreleased screen DCs after the
last library WEP, independently of memory DCs and the permanent host HDC.

The host device context therefore needs at least:

```text
target surface
current pen and brush
current drawing position
text/background colors and modes when required
bitmap stretch mode (one per DC, retained across bitmap selections)
clipping region
raster operation
viewport/window origins when required
selected bitmap, palette, or font when required
```

The first backend is now `PixelSurface`, a deterministic RGB8 software surface.
`Win16Drawing` registers guest HDC identities with persistent surfaces, identity
coordinates and a full-surface clip. Shared `Win16Api` supplies SetRect,
GetStockObject, FillRect and InvertRect. `PngWriter` uses
.NET zlib and a small RGB8 PNG encoder; no image dependency or native rendering
API is used in production. Modern Windows PatBlt is a test-only raster oracle.
Tutorial 09 runs original Mondrian BLANK/DRAWFRAME into this backend; broader
DC state listed above is introduced only when required. See the
[drawing proof and limits](tutorial-09-mondrian-frames.md).

[Hard Rain](research/hard-rain-execution.md) adds independent stock-brush
selection, pen width storage and Ellipse to that backend. A pen selection returns
the old pen; a brush selection returns the old brush. Width-two pens are currently
supported for Ellipse only. Its integer boundary/scanline renderer is deterministic
and bounded, but not pixel-exact native GDI: both widths are compared across all
ring radii used by the fixed profile, with color differences bounded to a one-pixel
neighborhood. General ellipse proportions have no such measured fidelity bound.
The profile also supplies the SDK pixel-aspect words, preventing division by zero
in original code and describing the square-pixel destination honestly.

[Shapes](research/shapes-execution.md) adds a separate bounded solid-brush pool,
null pens and Rectangle drawing with native-tested bounds. Stock objects never
consume owned capacity; a brush cannot be deleted while selected into any HDC.
The runtime reports brush ownership and checks it at shutdown. `Win16Color`
extracts RGB components from RGB/PALETTERGB colors under the owner's approved
true-color policy. Shapes' BLANK request
is accepted explicitly by its profile without creating palette state. Ellipse
filling retains its documented software approximation.

[AD_RSRC](research/ad-rsrc-investigation.md#logical-palette-lifetime) requires
an owned logical palette before drawing. CreatePalette copies a checked
LOGPALETTE and its entry flags into per-guest GDI storage. The caller may
immediately free the source buffer. [SelectPalette](win16-implementations.md#palette-selection)
exchanges the logical palette handle on one DC, initially DEFAULT_PALETTE.
DeleteObject releases an owned palette once no DC selects it. Creating
and selecting a palette leave RGB pixels unchanged. RealizePalette returns
zero on the true-color display. [Vertigo](research/vertigo.md) keeps
reserved logical palette indices beside the RGB pixels for AnimatePalette.
The presentation boundary still carries copied RGB only.

A deterministic software surface remains the preferred backend. Pixel-exact tests
are easier when antialiasing, GPU drivers, DPI, and presentation timing are not
part of the result.

A separate presenter can copy or upload completed pixels into WPF, WinUI,
Direct2D, Skia, or another modern shell.

### 3.8 After Dark host

The host constructs guest-compatible `AD_SYSTEM` and `AD_MODULE` records,
supplies a guest-visible HDC handle, invokes the module export using the correct
far Pascal ABI, and sequences lifecycle calls.

It also owns:

- Frame pacing and cancellation.
- Screen dimensions, aspect, bit depth, and DPI values reported to the module.
- Control values and modes.
- Surface publication.
- Logging and fault isolation.

Modern pacing adjustments must not silently alter the recovered simulation. A
uniform time-scale or presentation policy should be explicit.

## 4. Rendering data flow

A typical vector path crosses the boundary like this:

```text
CreatePen guest import
    -> host creates Pen object
    -> returns guest HPEN token in AX

SelectObject guest import
    -> resolves guest HDC and HPEN tokens
    -> updates host device-context state

MoveTo guest import
    -> updates current position

LineTo guest import
    -> rasterizes from current position with selected pen
    -> updates current position
    -> pixels now exist in the software surface
```

For bitmap APIs, a far pointer is translated into bounded guest memory and the
shim reads the bitmap metadata/pixels from that memory. The original module
never receives a direct pointer into the modern process.

Some modules perform large synchronous GDI bursts inside one `DRAWFRAME` call.
Publishing only after the call returns can hide progressive construction that
was visible on slower historical hardware. Profiles now support explicit
import-return checkpoints for intermediate images. Rainstorm and Zot! use this
mechanism; generic elapsed-time or operation-count publication is not implemented.

## 5. Reverse callbacks

Some USER APIs accept guest far procedure pointers, such as dialog procedures.
Those require the opposite transition:

```text
host API
    -> save host/shim execution state
    -> push callback arguments onto guest stack
    -> set guest CS:IP to callback far pointer
    -> run until a controlled callback return
    -> collect result and resume host API
```

This is nested and re-entrant. The initial drawing proof should avoid it by
injecting module settings directly. Add callback support only with a focused
test and a module that requires it.

## 6. Candidate execution strategies

### WineVDM sidecar

WineVDM already demonstrates Win16 execution on 64-bit Windows, NE loading,
Win16-to-Win32 relays, and handle conversion. A small Win16 runner could load an
`.AD` module and supply the After Dark host contract while a modern application
receives frames through a child window, capture bridge, or shared surface.

Advantages:

- Reuses a mature compatibility surface.
- Fastest route to proving an original module can run.
- Valuable oracle for traces and behavior.

Costs:

- Not designed as a small embeddable 64-bit library.
- Clean frame transport may require invasive integration.
- Distribution and modification carry licensing considerations.

### Custom in-process runtime

An embeddable CPU engine can run inside the 64-bit application while After
Darker owns NE loading and every host service.

Advantages:

- Explicit, inspectable control of every compatibility boundary.
- Direct access to the renderer and diagnostics.
- Only required APIs need to exist.

Costs:

- Loader, selector, ABI, handle, callback, and GDI semantics are ours to prove.
- CPU-engine protected-mode behavior remains an initial technical risk.
- Compatibility expands module by module.

These paths are not mutually exclusive. A WineVDM experiment can provide an
early execution proof and reference trace while the custom runtime develops.

## 7. First conformance ladder

Before attempting a complete module, prove each boundary separately:

1. Execute a generated 16-bit instruction sequence and inspect registers.
2. Establish two protected-mode selectors with different bases and limits.
3. Read and write through `DS`, `ES`, and `SS` and test segment overrides.
4. Perform near and far calls and returns across selectors.
5. Enter a synthetic gateway and report the correct selector/offset or mapped
   linear address.
6. Stop, mutate registers/stack, simulate Pascal `RETF n`, and resume safely.
7. Parse a real NE module without loading it.
8. Load segments and validate relocation results against an independent parser.
9. Route a tiny generated guest import through one host handler.
10. Construct the After Dark records and call a minimal test module.
11. Render deterministic pen/line operations to a software surface.
12. Attempt Mondrian as the first real-module vertical slice, guided by its
    static path analysis. Retain Spiral Gyra as a later line/pen target.

Each step should leave a test and an explanatory trace. A later step does not
erase uncertainty in an earlier one.

## 8. Safety boundary

Legacy machine code is untrusted input even when its provenance is familiar.
The runtime must provide:

- Checked segment limits and pointer arithmetic.
- Bounded memory and handle counts.
- Instruction/time budgets and cancellation.
- Re-entrancy and callback-depth limits.
- No arbitrary host filesystem or process access through incomplete shims.
- Symbolic failure for unsupported imports and invalid guest behavior.
- Optional out-of-process isolation for risky or broadly compatible modes.

The most compatible implementation is not automatically the safest one.

## Live WPF host

The [WPF player](wpf-player.md) owns one serialized background playback task.
The guest renders into its software surface; a one-frame mailbox copies only
the latest changed image to the UI, which alone touches WriteableBitmap.
No guest pointer or native handle crosses into WPF. Live pacing uses elapsed
time while educational captures preserve their deterministic clock.
For [Clocks](research/clocks.md), DOS date and time share the session's
startup snapshot through initialization. Each DRAWFRAME samples local
wall time once. BIOS ticks and Win16 elapsed time continue to use monotonic
elapsed time, independent of changes to the local clock.
The worker cancels at call boundaries, invokes original CLOSE and WEP from a
healthy stack, then disposes the engine. Faults bypass guest cleanup; native
resources are still released. UI close asynchronously awaits that worker.

## Ocuvera Toasters as a package consumer

The owner's intended downstream host is the randomized WPF screensaver suite
`ocuvera-toasters`. Its existing scene abstraction can present copied runtime
frames. Core/Runtime should remain independent of our console and WPF executables;
Ocuvera should supply selection, windows, input and presentation through a small
adapter. The owner permits changes to both projects' interfaces, including
awaitable shutdown with immediate completion for ordinary native scenes.

This is an integration goal, not a completed package or deployment proof.
Preserve guest ownership, bounded execution, intermediate images, explicit
dimensions and observable cleanup when evolving the library. Native asset
packaging, the Unicorn/CFG executable requirement, asynchronous host shutdown
and multi-monitor behavior need consumer acceptance tests. See the
[source-based assessment and milestones](ocuvera-compatibility.md).

## Shared module sessions

[The four bitmap modules](research/bitmap-module-family.md) extend Core with
resource lookup/DIB decoding, polygon filling and copied clipping regions.
An immutable `NeResourceCatalog` owns a file snapshot; `LoadBitmap` resolves a
checked guest identifier into a separately owned GDI bitmap. Its lifetime is
independent of both the module's local heap and DC selection. A selected clip
is copied device-coordinate geometry, not a retained region handle. Each
synchronous raster operation scopes that DC's clip and restores surface state
in `finally`. Bitmap-source reads are unaffected by source-DC clipping.
Canonical one-bit resources expand through destination text/background colors.
These services introduce no WPF dependency or change to `IAnimationSession`.
Region ownership is visible through additive `PlaybackResult` diagnostics.

[Penrose](research/penrose-regions.md) exercises the difference between drawing
and region creation. Both use the same integer polygon scanlines. Regions retain
complete signed coverage as disjoint rectangles, including geometry outside the
destination. Painting applies the DC clip later. An opt-in host drawing area
populates `AD_MODULE.hDrawRgn`. It can be read and selected but stays outside
the guest's deletable handles and leak counts.

[Mountains](research/mountains.md) uses the same scanlines with a fill rule
stored on each DC. `Polygon` reads that state and `CreatePolygonRgn` takes
its rule from the call. The guest supplies text bytes and colors to a bounded
software font renderer. Input remains host-owned, so the guest observes all
keys and buttons released. The guest controls landscape timing.

[Gravity](research/gravity-execution.md) adds separately owned color bitmaps and
memory DCs. A DC owns drawing attributes and a bitmap selection; deleting the DC
releases the selection while the bitmap's pixels survive. Bitmap ownership,
single-DC selection and shutdown cleanup are bounded and observable. Masked
BitBlt combines source, destination and selected brush through explicit ROP3
operations, independently of ROP2. These mechanisms remain in Core.

Named AD_SND imports use the same gateway and Pascal return machinery. The
shared `UnavailableAfterDarkSound` implementation consistently reports an
unavailable device and null sound handles; it does not decode resources, start
audio jobs or manufacture successful sound objects. Gravity's tolerance of that
path is established; other modules still need their own execution proof.

[Stained Glass](research/stained-glass-execution.md) extends the same shared GDI
model with per-DC window origins and ROP2. Logical coordinates remain signed
Win16 words; translation and clipping use wider host arithmetic. Selected pen
and brush drawing combines source and destination colors once per covered pixel.
Explicit-brush FillRect/FrameRect and SetPixel instead write their colors directly.
BitBlt snapshots its source for self-copies so overlapping writes cannot
smear the input. Distinct surfaces and [1:1 StretchDIBits](win16-implementations.md#stretchdibits)
use the same clipped copy loop with independent source storage.
[Compatible bitmap depth](win16-implementations.md#compatible-bitmaps)
comes from the selected bitmap on memory DCs. A monochrome mask is part
of color sprite composition. Its guest format survives DC deletion.
[CreateBitmap](win16-implementations.md#createbitmap) supplies the format
directly and uses the same pool for an empty one-bit allocation.
[GetBitmapBits and SetBitmapBits](win16-implementations.md#bitmap-bits)
use the same WORD-aligned stride as GetObject. AD_RSRC reads device rows
into guest memory, reflects each row and writes to a second bitmap.
The software surface only converts between packed rows and internal RGB.
[Text layout](win16-implementations.md#text-layout) keeps alignment on the DC.
GetTextExtent and TextOut share logical cell metrics. Only the raster step
applies the window origin and clips to the surface.
These mechanisms belong to Core. Module profiles only supply identity, controls and
observations. Width-three lines and ellipse strokes are documented software
approximations. No module-specific drawing backend or new host interface is needed.

The second executable target, [Spiral Gyra](research/spiral-gyra-execution.md),
shares `AfterDarkSession<TState>` with Mondrian. The generic runner owns segment
placement, native execution, import dispatch and lifecycle; typed profiles hold
artifact identity, host records and observations. Host slots are placed after
all loaded segments, preserving Mondrian's map while accommodating Spiral's
sixth segment. Profiles retain explicit per-invocation service budgets.

`SupportedModules` validates known hashes before guest creation. The WPF load
menu validates a selection before stopping the current worker, then awaits its
CLOSE/WEP/disposal before starting the new module through `IAnimationSession`.
Frame transport contains generic counters, not Mondrian rectangle counts.

GDI now models a selected solid pen and current point per HDC, with bounded,
reusable guest pen handles. `MoveTo` returns the previous packed position;
`LineTo` renders through the same deterministic software surface. This adds
five Win16 imports without introducing a module-specific drawing backend.

The third target, [Rainstorm](research/rainstorm-execution.md), adds a stock
black-pen lookup and a by-value POINT geometry import through the same gateway.
Its profile supplies fixed controls and SDK-sized module storage. Its lightning
path exposes a presentation boundary: two inversions occur within one DRAWFRAME.
Its profile now captures the image after the first InvertRect at `S2:02EB`,
using the shared mechanism below and an explicit 80-ms live hold. The second
inversion and subsequent rain updates execute normally; the completed frame
restores normal presentation. Guest countdown and completed pixels are unchanged.

[Aquatic Realm](research/ad-rsrc-investigation.md#the-184-bytes)
captures its own spawning message during INITIALIZE through an opt-in
TextOut checkpoint. The worker publishes the borrowed RGB image by copy
with zero draw calls and no additional pause. After BLANK, the regular
frame stream replaces it. Stopping during setup still waits for the
guest to return before cleanup.

[Zot!](research/zot-execution.md) now opts into such a policy. It draws and
erases lightning within one DRAWFRAME. Its hash-specific profile names two
original import-return addresses; `ImportFrameCapture` resolves them through
the load plan and matches phase, returned PC and import identity after gateway
dispatch. A synchronous managed callback copies the current pixels, without
changing guest code or registers. Reentrancy is rejected. The live worker
publishes through the existing mailbox and gives each changed image an 80-ms
hold, an explicit modern adaptation. Checkpoint counts and holds are bounded;
cancellation wakes the hold but still lets the guest return before CLOSE/WEP.
No GDI method contains module-specific presentation logic. `FrameInfo.IsIntermediate`
travels with the image through the mailbox, letting diagnostics distinguish a
checkpoint image from a completed call without inspecting its colors.

[Fade Away](research/fade-away-execution.md) adds host-provided initial pixels.
Profiles may supply an RGB image which the session copies before guest execution;
the default remains black and Fade Away supplies white. This is separate from
Windows drawing behavior and happens once per session. The original Radar path
erases the image in two passes and then stays black. A future desktop-image
source can use the same loading boundary without rewriting guest animation or
teaching GDI about screenshots. Its unused style imports are bound to named,
unsupported gateway entries, with no guessed ABI or automatic success.

## Rendering decision — 2026-09-21

The production renderer remains `Win16Drawing`, operating on our managed pixel
surfaces. The native Windows GDI spike did not show a clear delivery advantage
for Gravity/Puzzle and has been removed, including the extra drawing interface,
backend selector, native ownership model and dedicated-thread worker changes.
The existing sequential asynchronous playback owner remains. Direct Windows GDI
calls in conformance tests are test-only oracles, not an alternative runtime.
See [the decision record](research/native-gdi-spike-decision.md) before reopening
this experiment. Puzzle adds hand rolled scrolling to the existing bitmap copier;
it does not change the loader, gateway or presentation boundary.
