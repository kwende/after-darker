# Where to look in the runtime

The host owns a guest machine. Original x86 code owns its animation state.
When that code calls a Windows import, our gateway temporarily takes control,
reads the arguments, calls an ordinary C# method, and completes the return
that Windows would have performed. Execution then continues in the DLL.

For lifecycle ordering, see [session lifetime](mondrian-session.md). For the
larger boundaries and proof requirements, see [architecture](architecture.md).

## Where do I look?

| Question | Start here |
| --- | --- |
| Where do I supply an exact DLL? | [GuestLibrary](../src/AfterDarker.Runtime/GuestLibrary.cs) validates the hash and resident name. Pass it in the session's `libraries` argument. |
| Who decides between a guest export and C#? | [GuestLinker](../src/AfterDarker.Runtime/GuestLinker.cs) orders dependencies, assigns disjoint slots and gives [NeLoadPlan](../src/AfterDarker.Core/Ne/NeLoadPlan.cs) a far-address resolver. |
| Where do the other DLLs start and stop? | [AfterDarkSession.Libraries](../src/AfterDarker.Runtime/AfterDarkSession.Libraries.cs) maps them before descriptor installation, runs startup in dependency order and WEP in reverse. |
| Can LoadLibrary start another guest? | [Win16Api.Libraries](../src/AfterDarker.Core/Win16/Win16Api.Libraries.cs) tracks explicit references to started dependencies and two resident system identities. [GuestGlobalBlocks](../src/AfterDarker.Core/Win16/GuestMemory16.cs) supplies lengths for GlobalSize. |
| How can a DLL query its filename during startup? | [GuestModuleFiles](../src/AfterDarker.Runtime/GuestModuleFiles.cs) attaches a virtual path to each mapped instance. [GetModuleFileName](win16-implementations.md#guest-filenames) copies it into checked guest memory. |
| Where does an absent INI setting get its value? | [Win16Api.GetPrivateProfileString](../src/AfterDarker.Core/Win16/Win16Api.cs) copies the caller's default using the [Win16 buffer and return rules](win16-implementations.md#private-profile-strings). |
| How does a helper find its caller's resources? | [Win16ApiState](../src/AfterDarker.Core/Win16/Win16ApiState.cs) indexes heaps by DS. [FindResource](../src/AfterDarker.Core/Win16/Win16Api.Resources.cs) selects the catalog by the supplied instance. See the [trace and tests](research/ad-rsrc-investigation.md#shared-library-implementation). |
| Where is a mocked call coordinated? | [Win16ImportGateway.Dispatch](../src/AfterDarker.Runtime/Calls/Win16ImportGateway.cs) |
| Who reads arguments and removes the return frame? | [Win16Stack](../src/AfterDarker.Runtime/Calls/Win16Stack.cs) |
| What is the stack's byte layout? | [FarPascalWordFrame](../src/AfterDarker.Core/Win16/FarPascalWordFrame.cs) for Pascal and [Win16Stack](../src/AfterDarker.Runtime/Calls/Win16Stack.cs) for [far C calls](#far-c-calls). |
| Why are DS, DI, CX, or AX assigned? | [Win16RegisterConvention](../src/AfterDarker.Runtime/Calls/Win16RegisterConvention.cs) and [LibraryStartupContext](../src/AfterDarker.Runtime/Calls/LibraryStartupContext.cs) |
| Which import corresponds to this ordinal and signature? | [Win16Imports](../src/AfterDarker.Core/Win16/Win16Imports.cs) |
| How do words become handles, signed coordinates, or pointers? | [Win16ApiDispatcher](../src/AfterDarker.Core/Win16/Win16ApiDispatcher.cs) and [Win16ArgumentReader](../src/AfterDarker.Core/Win16/Win16ArgumentReader.cs) |
| What does the Windows method actually do? | [Win16Api](../src/AfterDarker.Core/Win16/Win16Api.cs) and [its implementation guide](win16-implementations.md) |
| How do local allocation, handles, locks, freeing and reuse work? | [Win16LocalHeap](../src/AfterDarker.Core/Win16/Win16LocalHeap.cs) and the [heap walkthrough](win16-local-heap.md) |
| What does LocalInit lock? | [Win16ApiState](../src/AfterDarker.Core/Win16/Win16ApiState.cs) keeps the [enclosing segment's lock count](win16-implementations.md#automatic-data-segment-locks) alongside its heap. |
| How do global handles get storage? | [GuestGlobalBlocks](../src/AfterDarker.Core/Win16/GuestGlobalBlocks.Heap.cs) owns Win16 lifetime and reports `GlobalHeapSnapshot`. [IGuestSegmentPool](../src/AfterDarker.Core/Win16/GuestMemory16.cs) separates it from [selector reuse, GDT updates and page mapping](../src/AfterDarker.Runtime/SegmentedGuest.DataSegments.cs). |
| What happens at byte 65,537? | [One handle across multiple segments](win16-implementations.md#one-handle-across-multiple-segments) and the [guest increment and access tests](../tests/AfterDarker.Tests/Conformance/MultiSegmentHeapTests.cs). |
| Can I watch x86 write to an allocated block? | [Tutorial10LocalHeap](../src/AfterDarker.Tutorials/Lessons/Tutorial10LocalHeap.cs), F5 profile **Tutorial 10 - local heap and guest writes** |
| Which heap does a local handle belong to? | [Win16CallContext](../src/AfterDarker.Core/Win16/Win16CallContext.cs) carries caller DS from the gateway; `Win16LocalHeap.RequireOwner` verifies it |
| Where can I inspect live allocations? | [LocalHeapSnapshot](../src/AfterDarker.Core/Win16/LocalHeapSnapshot.cs), exposed by session and playback results |
| What makes Lasers different? | [LasersProfile](../src/AfterDarker.Runtime/Modules/LasersProfile.cs), [LasersState](../src/AfterDarker.Runtime/Modules/LasersState.cs) and [execution evidence](research/lasers-execution.md) |
| Where does Magic supply its settings and expose its circular line history? | [MagicProfile](../src/AfterDarker.Runtime/Modules/MagicProfile.cs), [MagicState](../src/AfterDarker.Runtime/Modules/MagicState.cs) and [execution evidence](research/magic-execution.md); the guest updates that history itself |
| Where are String Theory's groups, history and colors observed? | [StringTheoryProfile](../src/AfterDarker.Runtime/Modules/StringTheoryProfile.cs), [StringTheoryState](../src/AfterDarker.Runtime/Modules/StringTheoryState.cs) and [evidence](research/string-theory-execution.md) |
| Where are Zot!'s fixed blocks, clock gate and flash points defined? | [ZotProfile](../src/AfterDarker.Runtime/Modules/ZotProfile.cs), [ZotState](../src/AfterDarker.Runtime/Modules/ZotState.cs) and [evidence](research/zot-execution.md) |
| Where are Hard Rain's drop records and square-pixel inputs? | [HardRainProfile](../src/AfterDarker.Runtime/Modules/HardRainProfile.cs), [HardRainState](../src/AfterDarker.Runtime/Modules/HardRainState.cs) and [evidence](research/hard-rain-execution.md) |
| Where does Shapes accept its palette request and expose its original random state? | [ShapesProfile](../src/AfterDarker.Runtime/Modules/ShapesProfile.cs), [ShapesState](../src/AfterDarker.Runtime/Modules/ShapesState.cs) and [evidence](research/shapes-execution.md) |
| How does Marbles start? | [MarblesProfile](../src/AfterDarker.Runtime/Modules/MarblesProfile.cs) provides the controls and expected count for [nine DOS requests](research/marbles.md#the-nine-interrupts). [GuestGlobalBlocks](../src/AfterDarker.Core/Win16/GuestGlobalBlocks.Heap.cs) handles the helper's zero-flag resizes. |
| How do old shapes change color? | [PixelSurface.Palette](../src/AfterDarker.Core/Rendering/PixelSurface.Palette.cs) tracks palette and index separately from RGB. [Vertigo](research/vertigo.md) calls AnimatePalette after painting. |
| How does Vertigo draw spirals? | The guest computes radial points. [PixelSurface.Pie](../src/AfterDarker.Core/Rendering/PixelSurface.Pie.cs) clips ellipse rows against them. |
| How does a logical palette outlive its input buffer? | [Win16Api.Palettes](../src/AfterDarker.Core/Win16/Win16Api.Palettes.cs) decodes the guest structure. [Win16Drawing.Palettes](../src/AfterDarker.Core/Win16/Win16Drawing.Palettes.cs) owns the copied entries until DeleteObject. |
| How does a guest recover the previous palette? | [SelectPalette](win16-implementations.md#palette-selection) returns the handle it replaces. [Win16DeviceContext](../src/AfterDarker.Core/Win16/Win16DeviceContext.cs) stores the selection and background flag. |
| Which dimensions does GetDeviceCaps report? | [Win16Drawing](../src/AfterDarker.Core/Win16/Win16Drawing.cs) queries the display retained by [Win16DeviceContext](../src/AfterDarker.Core/Win16/Win16DeviceContext.cs) across bitmap selections. |
| Who owns a GetDC(0) handle? | [Win16Drawing.ScreenDcs](../src/AfterDarker.Core/Win16/Win16Drawing.ScreenDcs.cs) gives each borrow independent state over the primary surface and retires it on ReleaseDC. |
| Where are Spheres' palette policy, square-pixel aspect and shading-band observations? | [SpheresProfile](../src/AfterDarker.Runtime/Modules/SpheresProfile.cs), [SpheresState](../src/AfterDarker.Runtime/Modules/SpheresState.cs) and [evidence](research/spheres-execution.md) |
| Where are Stained Glass's settings and original globals? | [StainedGlassProfile](../src/AfterDarker.Runtime/Modules/StainedGlassProfile.cs), [StainedGlassState](../src/AfterDarker.Runtime/Modules/StainedGlassState.cs) and [evidence](research/stained-glass-execution.md) |
| Where are coordinate origins and raster mixing stored? | [Win16DeviceContext](../src/AfterDarker.Core/Win16/Win16DeviceContext.cs) owns per-DC state; [RasterMix](../src/AfterDarker.Core/Rendering/RasterMix.cs) names the 16 bitwise operations |
| Where are guest RECTs moved, inflated and intersected? | [Win16Api.Rectangles](../src/AfterDarker.Core/Win16/Win16Api.Rectangles.cs) uses checked guest memory, signed words and alias-safe reads |
| Where do explicit brushes and SetPixel paint? | [Win16Drawing.Brushes](../src/AfterDarker.Core/Win16/Win16Drawing.Brushes.cs) separates API behavior from [PixelSurface.Brushes](../src/AfterDarker.Core/Rendering/PixelSurface.Brushes.cs) |
| Why do measurement and drawing agree? | [StatusFont](../src/AfterDarker.Core/Rendering/StatusFont.cs) supplies the cell metrics. [TextAlignment16](../src/AfterDarker.Core/Win16/TextAlignment16.cs) places the run. [Win16Drawing](../src/AfterDarker.Core/Win16/Win16Drawing.Colors.cs) updates the current position after successful output. |
| Who transfers the packed pixels? | [Win16Api.BitmapBits](../src/AfterDarker.Core/Win16/Win16Api.BitmapBits.cs) checks the owned handle and guest range. [PixelSurface.BitmapBits](../src/AfterDarker.Core/Rendering/PixelSurface.BitmapBits.cs) shares the GetObject stride and packs 24-bit colors or one-bit masks. The original helper mirrors sprites. |
| Where is the explicit one-bit format checked? | [Win16Api.CreateBitmap](../src/AfterDarker.Core/Win16/Win16Api.Bitmaps.cs) checks the planes, depth and null pointer before calling [CreateBlankBitmap](../src/AfterDarker.Core/Win16/Win16Drawing.Bitmaps.cs). |
| Which depth does a compatible bitmap get? | [Win16Drawing.Bitmaps](../src/AfterDarker.Core/Win16/Win16Drawing.Bitmaps.cs) records the current DC format with its allocation. [Win16DeviceContext.CopyDib](../src/AfterDarker.Core/Win16/Win16DeviceContext.cs) guards one-bit writes. |
| How do two guest pointers turn into a bitmap? | [Win16Api.StretchDIBits](../src/AfterDarker.Core/Win16/Win16Api.Bitmaps.cs) reads the header and packed rows. [DibBitmapDecoder](../src/AfterDarker.Core/Rendering/DibBitmapDecoder.cs) decodes the colors before [Win16Drawing](../src/AfterDarker.Core/Win16/Win16Drawing.Blits.cs) applies the DC's origin and clip. |
| Where does BitBlt preserve overlapping source pixels? | [Win16Drawing.Blits](../src/AfterDarker.Core/Win16/Win16Drawing.Blits.cs) validates DCs/ROP; [PixelSurface.Blit](../src/AfterDarker.Core/Rendering/PixelSurface.Blit.cs) snapshots and clips the copy |
| Who owns off-screen bitmaps and temporary memory DCs? | [Win16Drawing.Bitmaps](../src/AfterDarker.Core/Win16/Win16Drawing.Bitmaps.cs) separates pixel storage from DC selection and enforces ownership/capacity; [Gravity's guide](research/gravity-execution.md) follows their lifetimes |
| How do masks combine bitmap, brush and destination pixels? | [BitmapRasterOperation](../src/AfterDarker.Core/Rendering/BitmapRasterOperation.cs) names the ROP3 encodings; [PixelSurface.Blit](../src/AfterDarker.Core/Rendering/PixelSurface.Blit.cs) combines pixels and [PixelSurface.Pattern](../src/AfterDarker.Core/Rendering/PixelSurface.Pattern.cs) implements PATCOPY |
| What happens when a module calls the sound helper? | [UnavailableAfterDarkSound](../src/AfterDarker.Core/AfterDark/UnavailableAfterDarkSound.cs) returns consistent unavailable-device/null-handle responses; the ordinary import registry and gateway marshal its named AD_SND calls |
| Where are Gravity's controls and original ball positions? | [GravityProfile](../src/AfterDarker.Runtime/Modules/GravityProfile.cs) and [GravityState](../src/AfterDarker.Runtime/Modules/GravityState.cs); the host observes, rather than computes, the animation |
| Where are three-pixel lines approximated? | [PixelSurface.WideLine](../src/AfterDarker.Core/Rendering/PixelSurface.WideLine.cs) covers a round-ended stroke, mixing each pixel once even at overlapping end caps |
| Where are RGB and PALETTERGB interpreted? | [Win16Color](../src/AfterDarker.Core/Win16/Win16Color.cs); pens and brushes use the same explicit true-color policy |
| Where are brushes allocated, selected and deleted? | [Win16Drawing](../src/AfterDarker.Core/Win16/Win16Drawing.cs) owns the bounded brush pool; [PlaybackResult](../src/AfterDarker.Runtime/PlaybackResult.cs) exposes live/peak brush counts |
| Who writes the shared SDK record layout for newer modules? | [StandardModuleRecords](../src/AfterDarker.Runtime/Modules/StandardModuleRecords.cs); profiles supply the meanings of its four control words |
| Who runs and resumes machine code? | [SegmentedGuest.RunUntil](../src/AfterDarker.Runtime/SegmentedGuest.cs) |
| Where is the instruction budget chosen? | [ModuleProfile.InstructionLimit](../src/AfterDarker.Runtime/Modules/ModuleProfile.cs) supplies the default. [PenroseProfile](../src/AfterDarker.Runtime/Modules/PenroseProfile.cs) raises it for geometry generation. [AfterDarkSession](../src/AfterDarker.Runtime/AfterDarkSession.cs) passes the chosen value to the CPU. |
| How can a test inspect an unsupported import? | [AfterDarkSession diagnostics](../src/AfterDarker.Runtime/AfterDarkSession.Diagnostics.cs) can read a known Pascal frame and copy checked guest bytes and inspect detached DC or owned bitmap pixels only while faulted, before disposal. See the [mask captures](research/ad-rsrc-investigation.md#the-monochrome-masks). |
| What do the register snapshots mean? | [SegmentedGuest diagnostics](../src/AfterDarker.Runtime/SegmentedGuest.Diagnostics.cs) |
| How do we make the initial call into the DLL? | [GuestCallerBuilder](../src/AfterDarker.Runtime/Calls/GuestCallerBuilder.cs) |
| Who answers software interrupts? | [GuestInterruptDispatcher](../src/AfterDarker.Runtime/Calls/GuestInterruptDispatcher.cs) owns the [guest vector table](research/dos-source-reference.md#win87em-and-interrupt-vectors) and routes BIOS [time](../src/AfterDarker.Core/Win16/BiosClock.cs), DOS [date/time](../src/AfterDarker.Core/Win16/DosClock.cs) and [version](../src/AfterDarker.Core/Win16/DosVersion.cs). |
| Who chooses host-record and stack addresses? | [SessionMemoryLayout](../src/AfterDarker.Runtime/SessionMemoryLayout.cs) |
| How does Starry Night run from an EXE? | [StarryNightProfile](../src/AfterDarker.Runtime/Modules/StarryNightProfile.cs) provides the embedded dispatcher contract. [AfterDarkSession](../src/AfterDarker.Runtime/AfterDarkSession.cs) supplies SS and DGROUP together. |
| Where are the x87 sites, resident tables and region differences explained? | [Five original modules](research/five-originals.md) links the measured paths to their loader and service behavior. |
| Who sequences startup, frames, and shutdown? | [AfterDarkSession](../src/AfterDarker.Runtime/AfterDarkSession.cs) and [its diagnostic types](../src/AfterDarker.Runtime/AfterDarkSession.Diagnostics.cs) |
| Which module versions can run? | [SupportedModules](../src/AfterDarker.Runtime/SupportedModules.cs) |
| What differs between supported modules? | [ModuleProfile](../src/AfterDarker.Runtime/Modules/ModuleProfile.cs), [MondrianProfile](../src/AfterDarker.Runtime/Modules/MondrianProfile.cs), [SpiralGyraProfile](../src/AfterDarker.Runtime/Modules/SpiralGyraProfile.cs), [RainstormProfile](../src/AfterDarker.Runtime/Modules/RainstormProfile.cs), [FadeAwayProfile](../src/AfterDarker.Runtime/Modules/FadeAwayProfile.cs) |
| Who supplies an image for a module to erase? | `ModuleProfile.CreateInitialPixels` and [PixelSurface.LoadRgb](../src/AfterDarker.Core/Rendering/PixelSurface.cs); [Fade Away's input and completion](research/fade-away-execution.md) |
| How is a POINT passed by value? | [Point16](../src/AfterDarker.Core/Win16/Point16.cs), `Win16ArgumentReader.ReadPoint`, and the [Rainstorm notes](research/rainstorm-execution.md) |
| What may a UI call? | [IAnimationSession](../src/AfterDarker.Runtime/IAnimationSession.cs), [PlaybackOptions](../src/AfterDarker.Runtime/PlaybackOptions.cs), [PlaybackResult](../src/AfterDarker.Runtime/PlaybackResult.cs) |
| Who paces frames and owns the background guest? | [AfterDarkPlayback](../src/AfterDarker.Runtime/AfterDarkPlayback.cs) and [WPF guide](wpf-player.md). The same worker handles [Marbles board restarts](research/marbles.md#board-lifetime). |
| How can an image be presented before DRAWFRAME returns? | [ImportFrameCheckpoint](../src/AfterDarker.Runtime/Presentation/ImportFrameCheckpoint.cs) describes a profile's image boundary; [ImportFrameCapture](../src/AfterDarker.Runtime/Presentation/ImportFrameCapture.cs) matches it after gateway dispatch and emits `IntermediateFrameReady` |
| Where is Rainstorm's brief inverted image made visible? | [RainstormProfile.FrameCheckpoints](../src/AfterDarker.Runtime/Modules/RainstormProfile.cs) identifies the first InvertRect return; [the evidence](research/rainstorm-execution.md) explains its 80-ms hold |
| Can a presenter identify an intermediate image? | [FrameInfo.IsIntermediate](../src/AfterDarker.Runtime/LatestFrameMailbox.cs) is copied atomically with the pixels; WPF's `--smoke-intermediate` mode requires that marker |
| Where are selected pens, brushes and the current point stored? | [Win16Drawing](../src/AfterDarker.Core/Win16/Win16Drawing.cs), [Win16Pen](../src/AfterDarker.Core/Win16/Win16Pen.cs) and [Win16DeviceContext](../src/AfterDarker.Core/Win16/Win16DeviceContext.cs) |
| Where are ellipse outlines, fills and the raster approximation explained? | [EllipseRasterizer](../src/AfterDarker.Core/Rendering/EllipseRasterizer.cs) builds row spans; [Hard Rain's notes](research/hard-rain-execution.md) record the native comparison |
| Where do operations become pixels? | [PixelSurface](../src/AfterDarker.Core/Rendering/PixelSurface.cs) and [CosmeticLineRasterizer](../src/AfterDarker.Core/Rendering/CosmeticLineRasterizer.cs) |
| Which tests explain the different Rectangle/FillRect bounds? | [SelectedRectangleRasterTests](../tests/AfterDarker.Tests/Conformance/SelectedRectangleRasterTests.cs) and the existing [RectangleRasterTests](../tests/AfterDarker.Tests/Conformance/RectangleRasterTests.cs); [WindowsShapeOracle](../tests/AfterDarker.Tests/Conformance/WindowsShapeOracle.cs) supplies native shape pixels only in tests |

Folders group responsibilities; new runtime files retain the `AfterDarker.Runtime`
namespace. The `.Diagnostics.cs` files hold nested types on partial classes so
existing tutorial type names remain usable. Import traces now use the independent
`Win16CallTrace` type. The former session-level `DispatchImport` helper has moved
to `Win16ImportGateway.Dispatch`.

## Following one mocked call

```mermaid
flowchart TD
    A[Guest CALL FAR] --> B[CPU hook stops at gateway]
    B --> C[RunUntil regains managed control]
    C --> D[Win16ImportGateway resolves binding]
    D --> E[Win16Stack.ReadCallFrame]
    E --> F[Win16ApiDispatcher reads typed arguments]
    F --> G[Win16Api performs service]
    G --> H[Win16RegisterConvention.WriteReturnRegisters]
    H --> I[Win16Stack.ReturnToCaller]
    I --> J[RunUntil resumes at restored CS:IP]
```

`EmuStop` ends the current blocking engine run. It neither destroys the CPU nor
returns from the guest procedure. The gateway completes that guest return
after managed execution regains control.

For profiles with intermediate-image checkpoints, the session observes the
completed import return between `ReturnToCaller` and native resume. It matches
the import and returned PC, copies pixels and calls the presenter on the same
worker. This is a host callback with no guest reentry, not an additional Win16
import or a modification of the guest's stack. See [Zot!'s flow](research/zot-execution.md).

For a three-word Pascal call, the stack at the gateway is:

```text
Increasing addresses within SS:
SP + 0   saved IP              <- next instruction after CALL FAR
SP + 2   saved CS
SP + 4   third argument        <- pushed last
SP + 6   second argument
SP + 8   first argument        <- pushed first

after return: SP = old SP + 4 + 6; IP = saved IP; CS = saved CS
```

The CPU made this frame. `ReadCallFrame` validates SS, bounds, whole-word
arguments and an executable return address before any service side effect.
It leaves registers unchanged and returns words in source order.
`ReturnToCaller` models `RETF 6`: restore CS:IP and advance SP past the frame
and arguments. It does not erase memory. AX/DX results are a separate concern,
handled first by `WriteReturnRegisters`. Void functions preserve those registers.

For Pascal, the source-ordered words still need interpretation. A far pointer is selector
then offset; a DWORD is high word then low word. `Win16ArgumentReader` groups
each pair as one parameter and interprets signed coordinates without changing
their bits.

### Far C calls

For [wsprintf](win16-implementations.md#wsprintf), the import binding
specifies C order, eight **fixed** argument bytes and a variable tail.
Here is the stack of [AD_RSRC's first call](research/ad-rsrc-investigation.md#the-sea-floor-bitmap).

```text
Increasing addresses within SS
SP + 0   saved IP
SP + 2   saved CS
SP + 4   destination offset     <- first parameter
SP + 6   destination selector
SP + 8   format offset
SP + A   format selector
SP + C   700                    <- first variable word

gateway RETF     SP = old SP + 4
guest ADD SP,10  SP = old SP + 4 + 10
```

`Win16Stack` reads the fixed words in increasing address order.
`Win16ArgumentReader` assembles each pair low word first. For a variadic
binding, `Win16ImportGateway` supplies a checked word reader through the
call context. Each format conversion that needs a word advances that
reader. Only consumed words enter the trace. The reader checks the guest
stack ceiling on each request. A C frame carries no count of the arguments
actually pushed, so the format still has to agree with the caller.

## Register assignments have different reasons

`SetUpPrologRegisters` means host preparation before NE startup. It does not
replace the DLL's compiler-generated function prologue, nor run before every
mocked API. The DLL's own instructions still execute.

| Assignment | Purpose |
| --- | --- |
| Startup DS = automatic-data selector | Address the DLL's globals. |
| Startup DI = instance token | Our narrow loader uses the same selector as the instance identity. |
| Startup CX = NE heap size | Report the local heap reservation to the compiler runtime. |
| Startup ES:SI = 0:0 | Supply a null optional command-line pointer. |
| Startup SS:SP = stack selector and empty offset | Supply storage for CALL, PUSH and stack frames. |
| Startup BP = 0 | Terminate the initial frame chain. |
| Before MODULE, DS = host-data selector | Exercise the DLL export prologue's DS setup and restoration. |
| API word result: AX | Return a word value to the guest. |
| API DWORD/far pointer result: DX:AX | Return high and low words in their prescribed registers. |
| GlobalLock also sets CX | Supply its additional selector result. |
| GlobalHandle returns DX:AX | DX repeats the selector, AX recovers the HGLOBAL via [HandleFor](../src/AfterDarker.Core/Win16/GuestGlobalBlocks.Heap.cs). See the [original helper round trip](research/ad-rsrc-investigation.md#movable-filename-buffer). |
| Far return: CS, IP, SP | Restore control flow and remove arguments. |

AX is not assigned fabricated success before DLL startup. The original DLL
returns it. `GuestCallerBuilder` emits a real CALL FAR and memory store of the
returned AX; the host later compares the register and stored values.

For BIOS INT 1Ah and DOS INT 21h, Unicorn advances IP without pushing an
interrupt frame. `SegmentedGuest` verifies that contract. `GuestInterruptDispatcher`
writes only the requested service's result registers. No RETF or IRET is needed.
`AfterDarkSession.DrawFrame` calls `GuestInterruptDispatcher.BeginFrame` once
before entering the guest. It samples [session time](../src/AfterDarker.Runtime/SessionTiming.cs)
for both DOS date and time calls. See the [Clocks proof](research/clocks.md).
See the [interrupt tests](../tests/AfterDarker.Tests/Conformance/DosInterruptTests.cs)
and [DOS source reference](research/dos-source-reference.md#ad_rsrc-and-the-dos-version).

## Drawing state and pixels

For the bitmap/resource family, start with these purpose-named files:

| Question | Implementation |
| --- | --- |
| Where does a resource name become a file range? | `Core/Ne/NeResourceCatalog.cs`, `NeResourceAlias.cs` |
| Where are packed image bytes turned into RGB? | `Core/Rendering/DibBitmapDecoder.cs`, `DecodedBitmap.cs` |
| Where does a guest LoadBitmap call create an HBITMAP? | `Core/Win16/Win16Api.Resources.cs`, `Win16Drawing.Bitmaps.cs` |
| Where do selected regions constrain pixels? | `Win16Drawing.Regions.cs`, `Win16DeviceContext.Draw`, `PixelSurface.Clipping.cs` |
| Why do text colors matter to sprites? | `Win16Drawing.Colors.cs`, `Win16Drawing.Blits.cs` |
| Where is GeoBounce's polygon filled? | `Win16Api.Polygons.cs`, [shared scanlines](../src/AfterDarker.Core/Rendering/PolygonScanlines.cs), `Rendering/PixelSurface.Polygon.cs` |
| How does Penrose construct and combine polygons? | [Region bands](../src/AfterDarker.Core/Rendering/RegionBands.cs), [immutable coverage](../src/AfterDarker.Core/Rendering/RasterClipRegion.cs), [handles and host drawing area](../src/AfterDarker.Core/Win16/Win16Drawing.Regions.cs), [frames](../src/AfterDarker.Core/Rendering/PixelSurface.Regions.cs) and [evidence](research/penrose-regions.md) |
| How does Mountains draw its status line and terrain? | [Profile](../src/AfterDarker.Runtime/Modules/MountainsProfile.cs), [counted text](../src/AfterDarker.Core/Win16/Win16Api.Colors.cs), [status font](../src/AfterDarker.Core/Rendering/StatusFont.cs), [raster](../src/AfterDarker.Core/Rendering/PixelSurface.Text.cs), [per-DC fill mode](../src/AfterDarker.Core/Win16/Win16Drawing.Polygons.cs) and [evidence](research/mountains.md) |

The [resource walkthrough](ne-bitmap-resources.md) connects these responsibilities;
Tutorial 11 uses the same catalog and decoder without CPU execution. Module
profiles supply only artifact identity, controls and checked global observations.

An HDC identifies `Win16DeviceContext`, retaining separate pen/brush slots, current
position, window origin and ROP2. `Win16Drawing` owns the HDC/object registries and lifetimes.
`PixelSurface` owns bytes, clipping and change counts. `CosmeticLineRasterizer`
names the longer-axis step and shorter-axis rounding separately. Clipping
follows pixel generation so an off-screen start cannot change rounding phase.

The raster is compared with modern native GDI in 1,500 line cases. This is a
measured compatibility result, not complete historical Win3.1 fidelity.
Ellipse uses a separately documented software policy: its tested Hard Rain ring
sizes stay within one pixel of native GDI colors, but are not pixel-exact.
The pen carries its width; a brush selection never replaces the selected pen.
Stained Glass's [execution guide](research/stained-glass-execution.md) explains
which calls use ROP2, why XOR requires single coverage, and why overlapping
BitBlt reads a source snapshot. These drawing services remain independent of
module profiles and WPF.

Gravity extends the same model with selected color bitmaps. A bitmap owns pixels;
a memory DC owns attributes and a selection. Deleting a DC releases its selection
without deleting its bitmap. Explicit ROP3 mask operations combine bitmap, brush
and destination independently of ROP2. The [Gravity guide](research/gravity-execution.md)
connects this lifetime to the original module's construction and drawing calls.

## Tutorials and contribution style

Lessons 01–04 keep tiny CPU experiments local. Lesson 06 also retains an
explicit loader/caller/gateway walkthrough. That duplication is intentional
teaching material, now identified in comments. Extend the shared runtime for
new player behavior; use those lessons to understand its foundations. Lessons
08/09 already use the shared session.

Prefer purpose-named types, descriptive variables and ordinary control flow.
A method such as preparing startup inputs or returning to a caller should
locate the mechanism and keep its register writes visible. Avoid generic
frameworks that make readers chase indirection to discover intent.

XML summaries, parameter descriptions and `see` references supply IntelliSense.
Core and Runtime emit XML documentation beside their assemblies for library
consumers. Older undocumented APIs remain incremental work: missing-comment
warnings are suppressed, while malformed XML and unresolved references remain
compiler diagnostics. Local variables use descriptive names and ordinary
comments; C# does not attach XML member documentation to local-variable tooltips.

The recovered SDK supplies real structure names, but this pass does not expand
the narrow guest allocations or explain the two extra compatibility words.
See [SDK findings](research/after-dark-sdk.md).

## Verification

[Win16CallingConventionTests](../tests/AfterDarker.Tests/Conformance/Win16CallingConventionTests.cs)
check startup inputs, non-mutating frame reads, cleanup and invalid-frame
rejection. Import-gateway tests execute real tiny far calls through the shared
gateway, checking signedness, pointer translation, results and stack cleanup.
Original-module tests cover lifecycle, state, deterministic pixels, budgets
and shutdown. See [testing](testing.md) for the default and opt-in commands.

## Puzzle and scrolling

- `Runtime/Modules/PuzzleProfile.cs`: exact artifact, settings, checked globals and starting image.
- `Core/Win16/Win16Api.Rectangles.cs`: guest-memory CopyRect/UnionRect helpers.
- `Core/Win16/Win16Api.Scrolling.cs`: checked guest RECT inputs and writable output.
- `Core/Win16/Win16Drawing.Scrolling.cs`: clipping, overlap-safe copying through PixelSurface and exposed bounds.
- `Tutorials/Lessons/Tutorial12Puzzle.cs`: bounded original-code playback and PNG report.
- `Tests/Conformance/ScrollingRasterTests.cs`: direct native test oracle; no production native backend.

Paths above are relative to their corresponding projects under `src/` or `tests/`.
See [Puzzle](research/puzzle-execution.md) and [the archived native decision](research/native-gdi-spike-decision.md).

## Application deployment and native-engine diagnostics

- `build/AfterDarker.UnicornAppHost.targets`: executable-host opt-in to CFG
  configuration for build/publish; a Runtime reference alone does not opt in.
- `tools/configure-unicorn-apphost.ps1`: scoped editbin call and final PE flag check.
- `src/AfterDarker.Runtime/Diagnostics/NativeRuntimeDiagnostics.cs`: source-owned
  16-bit execution plus hook stop/resume inside the consuming process.
- [LocalAppData publishing](localappdata-publishing.md): both Visual Studio
  profiles, Ocuvera `.scr` ordering and installed-process acceptance.

## Ocuvera consumer boundary

- `SupportedModules.Artifacts` / `SupportedArtifact`: canonical original identities.
- `AfterDarkLibrary` pairs modules with `SupportedArtifact.RequiredLibraries`
  and `RequiredBitmap` after bounded discovery. `ReadForPlayback` verifies
  all files again. [Globe](research/globe.md) keeps the read-only file cursor
  in Win16ApiState and supplies the bytes through [file services](../src/AfterDarker.Core/Win16/Win16Api.Files.cs).
- [AquaticRealmProfile](../src/AfterDarker.Runtime/Modules/AquaticRealmProfile.cs)
  selects controls, loading image and budgets. [DLL unload](../src/AfterDarker.Runtime/AfterDarkSession.Libraries.cs)
  hands the returning DLL's code selectors to [the heap](../src/AfterDarker.Core/Win16/GuestGlobalBlocks.Heap.cs)
  for GMEM_SHARE cleanup after WEP.
- `AfterDarkPlayer`: one worker/mailbox with observable completion and awaited stop.
- In Ocuvera, `Modules/AfterDark/AfterDarkModule.cs` owns the original shuffled bag;
  `AfterDarkScene.cs` owns the UI bitmap and player lifetime.
- Ocuvera's `ScreensaverSceneHost`, `ScreensaverWindowManager` and `ScreensaverManager`
  propagate awaitable shutdown from input/rotation to the worker before disposing UI.

See [the integration guide](ocuvera-integration.md) for the complete ownership flow.
