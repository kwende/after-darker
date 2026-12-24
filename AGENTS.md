# AGENTS.md

## Purpose

After Darker exists to run original 16-bit Windows After Dark screensaver
modules inside a modern 64-bit application without requiring a complete legacy
Windows virtual machine.

The project is investigatory, educational, and preservation-minded. Its goal is
not merely to imitate the pictures produced by old modules. The defining goal
is to execute their original Win16 machine code while providing the smallest
credible compatibility environment around it:

```text
original .AD module
    -> Win16 NE loader and segmented execution
    -> intercepted KERNEL / USER / GDI imports
    -> After Dark host contract
    -> modern render surface and application shell
```

The user values understanding as highly as implementation. Explain the mental
model behind meaningful changes, record proof boundaries, and leave the code
more inspectable than you found it.

## Milestone 1 scope

The owner approved a fixed **26-screensaver v1 scope on 2026-09-27**, followed
by integration into Ocuvera Toasters. Treat
[Milestone 1](docs/milestones/milestone-1.md) and its
[identity/status manifest](docs/milestones/milestone-1.json) as authoritative
for selection and progress. Older readiness lists are research, not additional
release requirements. More screensavers are optional after this milestone.

- The owner authorized integration of the currently supported subset on October 4.
  Continue the remaining selected originals without expanding the 26-module scope;
  preserve the shared consumer contract while doing so.
- One verified version per selection is sufficient; retain distinct versions
  and identify the supported bytes by hash. Record aliases and target changes.
- Distinguish production support, diagnostic success, identity investigation
  and Ocuvera integration. Do not count WineVDM playback or native recreations
  as completion in our runtime.
- Keep existing out-of-scope profiles working. Focus tracing and new shared
  services on selected modules; do not require an exhaustive Wine port or
  whole-collection audit before advancing a bounded next step.
- Update the milestone document and manifest when support advances.

## Product Boundary

After Darker is a narrow compatibility layer, not a general Windows 3.1
emulator.

In scope:

- Parsing and validating 16-bit New Executable (`NE`) modules.
- Emulating the x86 behavior required by supported After Dark modules.
- Modeling selectors, segmented memory, far pointers, and Win16 calling
  conventions faithfully enough for those modules.
- Resolving NE imports to host-managed gateway entries.
- Implementing an evidence-driven subset of Win16 `KERNEL`, `USER`, and `GDI`.
- Recreating the After Dark module lifecycle and data structures.
- Translating GDI behavior into a modern, observable rendering surface.
- Tracing, diagnostics, deterministic tests, and conformance comparisons.

Not initially in scope:

- Booting DOS or Windows 3.1.
- Emulating BIOS, disks, video cards, printers, or an entire desktop.
- General compatibility with arbitrary Win16 applications.
- Rewriting every module natively as a substitute for original-code execution.
- Perfect settings dialogs, sound, helper DLLs, or obscure GDI behavior before
  a target module demonstrates that they are required.

### Color playback policy

- Target color playback for every screensaver. Optional grayscale/monochrome
  modes are outside the required compatibility scope.
- If grayscale behavior adds implementation, palette, testing or UI complexity,
  bypass that branch and force the module's color mode through profile controls
  and advertised display capabilities where possible. This is authorized by the
  owner; no additional confirmation is needed for that scope choice.
- Document the color-mode choice as a host adaptation. Grayscale support may be
  added independently by future contributors and must not block module completion.
- Apply this policy to optional modes and capability branches; preserve the
  guest's chosen RGB values, including intentional black, white and gray pixels.

Native recreations may be used as behavioral oracles and educational examples,
but they must be labeled clearly. A native recreation is not evidence that the
original `.AD` code executed successfully.

## Compressed Mental Model

Think of the runtime as three replaceable pieces:

1. **Guest machine**: registers, flags, segmented memory, and instruction
   execution.
2. **Win16 personality**: NE loading, relocations, imports, handles, ABI
   marshaling, and the supported API subset.
3. **After Dark host**: lifecycle messages, settings structures, timing, and an
   HDC-like surface whose operations become modern pixels.

The import gateway is the central seam. The loader patches an imported far call
to a host-owned synthetic `selector:offset`. When execution reaches the
gateway, the runtime identifies an `ImportBinding`, leaves the guest execution
loop, reads Pascal arguments from the guest stack, invokes a typed host handler,
writes the return value, simulates the correct far return and stack cleanup,
then resumes the module.

The synthetic gateway is our runtime design, not a magical address range
provided by x86 or automatically understood by a CPU emulator.

## Ocuvera Toasters Compatibility Goal

The intended downstream home for this runtime is the owner's
`ocuvera-toasters` screensaver suite (local checkout: `C:\repos\ocuvera-toasters`).
Original AD modules should become selectable members of its randomized WPF
collection alongside its native recreations. Treat package consumption by that
suite as an architectural requirement, not as an already-proven integration.
See [the compatibility assessment](docs/ocuvera-compatibility.md) for the source
snapshot, proposed work and acceptance checks.

- Keep `AfterDarker.Core` and `AfterDarker.Runtime` usable without our WPF
  executable, console runner or developer checkout. Ocuvera should consume the
  runtime through a library reference and a small scene adapter; it should not duplicate
  the NE loader, Win16 services or module profiles.
- The September 29 integration scope uses one **After Dark** collection entry
  selecting an available supported original internally. Preserve per-original
  identities for diagnostics; individual outer catalog entries are optional.
  The owner prefers a Visual Studio folder-publish profile targeting
  `%LOCALAPPDATA%\OcuveraToasters` on two owned machines with Visual Studio
  (October 4). Complete Release output is acceptable for the first proof.
  Keep deployment minimal: an installer and clean-machine support are not required. Project references are acceptable for the first
  consumer; NuGet publication and single-file `.scr` bundling must not block it.
  See [the implemented integration](docs/ocuvera-integration.md) and [original plan](docs/ocuvera-integration-plan.md).
- The owner controls both projects and explicitly permits evolving Ocuvera's
  interfaces. Prefer a clear shared lifecycle over awkward workarounds for its
  current synchronous scene contract. Existing native scenes can complete new
  asynchronous lifecycle methods immediately when they have no work to do.
- Preserve one sequential owner per guest, bounded execution, observable
  completion/failure and awaitable shutdown. Rotation and application exit must
  account for active workers; never move guest execution onto WPF's render
  callback or silently abandon a worker during disposal.
- Transfer copied pixels and typed metadata across the presentation boundary.
  WPF objects belong to the UI thread. Preserve intermediate images needed by
  Rainstorm/Zot!, bounded buffering, and explicit guest-resolution/scaling rules.
  The December 24 owner request supersedes September 30 secondary blanking.
  Original AD playback mirrors one UI-owned bitmap across all displays via
  Ocuvera's MirroredBitmap mode. Keep one guest, worker and mailbox consumer.
  Secondary windows only present that bitmap. Do not start per-monitor guests,
  consume the mailbox per display or coordinate independent random seeds.
- Give originals stable identities distinct from native recreations. Discover
  user-supplied files through supported artifact identities, not filenames alone.
  Packages must not contain proprietary AD files or require the local `/ad/`
  folder. Adding a supported profile should not require another renderer in
  Ocuvera. The color-playback policy applies to both hosts.
- Keep native dependency delivery and executable requirements inspectable.
  Initial compatibility targets Windows x64/.NET 10 with a complete folder
  installation; single-file `.scr` publication is optional. Our current Unicorn/CFG apphost workaround is
  a consumer integration concern; never silently patch arbitrary executables,
  the shared .NET host or system policy from a package.
- When changing public contracts, timing, presentation, lifecycle or deployment,
  assess this consumer and update the compatibility notes. Interfaces may evolve;
  document the corresponding adapter changes and proof gaps. Recheck Ocuvera's
  current source before implementation rather than treating the assessment as a
  frozen external API. Keep our educational console and standalone WPF host as
  first-class consumers of the same foundation.

## Authoritative Project State

Before substantial work, read:

1. `README.md`
2. `docs/architecture.md`
3. `docs/current-status.md`
4. The affected code and tests

`docs/current-status.md` is the living record of what has actually been proven.
Append meaningful discoveries, decisions, risks, and next steps before ending a
substantial session. Do not silently promote hypotheses from
`docs/architecture.md` into facts.

When behavior or an architectural boundary changes, update the explanatory
documentation in the same pull request.

## Evidence Discipline

- Distinguish four categories explicitly: artifact fact, observed runtime
  behavior, reasoned inference, and modern adaptation.
- Record source artifact hashes when they anchor a discovery, but do not commit
  proprietary modules or personal reference media.
- Use imports, relocations, disassembly, SDK declarations, traces, and pixel
  output as evidence. A module name or visual resemblance is not algorithmic
  proof.
- Treat `.A$` files as possible installer-compressed payloads, not automatically
  as executable NE modules or corrupt archives.
- Skip password-protected archives that do not open normally. Do not attempt to
  crack them.
- Preserve original behavior by default. Label pacing, scaling, antialiasing,
  palette, DPI, and presentation changes as host adaptations.
- A smoke test proves execution survived; it does not prove visual fidelity.
- When a DOS service needs implementation or behavioral clarification, consult
  the local Microsoft MS-DOS sources at `C:\repos\MS-DOS` and the
  [DOS source reference](docs/research/dos-source-reference.md). Cite the DOS
  version, revision, and relevant symbol alongside the API contract. These
  sources are a research reference, not evidence for Win16 KERNEL/USER/GDI
  semantics or a requirement to boot DOS.

## Architecture Rules

- Prefer readable, discoverable mechanisms over compact or optimized code.
  Separate startup register conventions, import dispatch, stack returns, API
  behavior, and rendering into purpose-named methods/types. Use descriptive
  variable names and one responsibility per file where practical. Add meaningful
  XML documentation for types and members, explain invariants in comments, and
  link code to the relevant Markdown guide. Update `docs/runtime-code-map.md`
  when moving a responsibility. Keep early tutorial duplication explicit.
- Keep the NE parser independent from the CPU engine, Win16 shims, and renderer.
- Keep the CPU engine behind a small interface so an initial engine can be
  replaced without rewriting the loader or host.
- Do not choose an x86 engine based only on its claim to support 16-bit mode.
  First prove protected-mode selector bases and limits, segment overrides, far
  calls and returns, gateway reporting, and safe resume behavior.
- Resolve imports through a canonical registry keyed by module plus ordinal or
  name. Store calling convention, argument layout, return layout, and handler
  identity in an inspectable `ImportBinding`-style record.
- Prefer one host-gateway mechanism with a lookup table over scattered special
  cases embedded in instruction execution.
- Dispatch host services outside the emulator hook when practical. Treat the
  hook as a controlled exit, not a place to hide application logic.
- Never expose native host pointers to guest code. Represent Win16 handles and
  far pointers with explicit guest-owned values and checked translation.
- Model GDI as a stateful device context, not merely a writable pixel pointer.
  Pens, brushes, selected objects, current position, clipping, raster
  operations, and object lifetimes matter.
- Keep original GDI semantics separate from the final display backend. A
  software pixel surface is preferred for deterministic conformance tests.
- Support reverse host-to-guest callbacks only when a target module requires
  them. They are a distinct re-entrant execution boundary and must be tested as
  such.
- Bound instruction counts, memory, recursion, callbacks, and frame time. Old
  native code should never be allowed to hang or corrupt the modern host.

## Incremental Delivery Order

Prefer narrow vertical proofs over a broad incomplete emulator:

1. Characterize target artifacts and build an import/API census.
2. Prove the chosen CPU engine's segmented protected-mode behavior.
3. Parse NE metadata without executing it.
4. Load segments and apply internal relocations deterministically.
5. Route one synthetic imported far call through the host gateway and back.
6. Invoke a minimal After Dark lifecycle function with known guest structures.
7. Render a small, deterministic GDI subset to a software surface.
8. Execute a low-import module such as Spiral Gyra end to end.
9. Expand the compatibility surface only when another module supplies evidence
   for the need.

WineVDM/OTVDM is valuable prior art and may serve as a sidecar experiment or
behavioral oracle. Do not vendor, fork, or distribute it without documenting
the technical reason and reviewing its licensing consequences. A custom
in-process engine remains an architectural option, not a proven decision.

## Testing and Diagnostics

- For compiler-built Win16 test fixtures, use the pinned setup and reproduction
  instructions in [docs/watcom-toolchain.md](docs/watcom-toolchain.md).
  The current installation is `C:\tools\open-watcom\2026-09-01`; do not silently
  substitute a rolling Watcom build or commit the installed toolchain.
- Make parser, relocation, selector, ABI, handle, and raster tests deterministic.
- Prefer tiny hand-authored guest programs for CPU and gateway conformance before
  using a complete `.AD` module.
- Every supported import needs tests for argument order, signedness, pointer
  translation, return registers, and stack cleanup.
- Make instruction traces, import traces, selector maps, handle tables, and
  frame captures available as opt-in diagnostics.
- Compare both state and pixels where possible. For randomized modules, hold a
  seed constant while changing only the behavior under test.
- Unknown imports should fail with a symbolic diagnostic, not an unexplained
  invalid-instruction or unmapped-memory error.

## Repository and Artifact Safety

- Never commit original After Dark modules, installers, archives, ISOs, virtual
  disks, screenshots, or videos unless the user explicitly establishes that
  they are redistributable and asks for that exact addition.
- Use local bring-your-own-module paths for integration tests. Keep public tests
  self-contained or generated from source.
- For extracting additional inputs from a Windows 98 VM, follow
  [the VirtualBox file-transfer guide](docs/virtualbox-file-transfer.md). Recheck
  the attached disk, powered-off state and snapshots; keep each collection and
  its helper files under the ignored root `ad/` tree.
- Preserve distinct module/helper versions across imports. The owner accepts
  old and updated versions, but never overwrite by filename: retain original
  paths in separate collection folders and compare full SHA-256 hashes. If
  renaming is necessary, retain the original identity in a local inventory.
- Do not log personal paths, binary contents, or unrelated private data in
  public artifacts.
- Preserve unrelated work in a dirty worktree. Do not reset, discard, or rewrite
  user changes.
- Do not add dependencies casually. Record why a dependency is needed, which
  layer owns it, and its license.

## Git Workflow

- `main` is protected and represents reviewed, explainable progress.
- Create a focused branch for changes and merge through a pull request.
- Do not push directly to `main` after repository bootstrap.
- Keep commits small enough that loader, emulator, compatibility, and renderer
  changes can be reviewed independently.
- A pull request should state what is proven, what remains inferred, how it was
  tested, and whether it expands the supported Win16 surface.

## Definition of Done

A compatibility feature is done when:

- Its layer and responsibility are clear.
- Relevant deterministic tests pass.
- Failures are bounded and diagnosable.
- The proof boundary is documented.
- `docs/current-status.md` records the result.
- The user can understand the under-the-hood behavior without reverse
  engineering the implementation again.

## Rendering decision: consult before repeating the experiment

Production playback uses our **hand rolled** C# GDI implementations. The 2026-09-21
Gravity/Puzzle spike compared those with **native** Windows GDI plus compatibility
work. It did not establish a clear quicker/easier delivery path, so the native
playback backend was removed. Read [the decision and preserved examples](docs/research/native-gdi-spike-decision.md)
before proposing the same experiment again. Native Windows calls remain useful
as test-only conformance oracles. Revisit production delegation only against a
specific new blocker with a credible reduction in total implementation and
maintenance work. Wine and other reuse options remain a separate open discussion;
this decision does not evaluate them all.
