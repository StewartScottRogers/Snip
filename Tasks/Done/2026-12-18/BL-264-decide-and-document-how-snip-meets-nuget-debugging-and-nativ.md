---
id: BL-264
title: Decide and document how Snip meets NuGet debugging and Native AOT requirements
priority: High
assignee: Claude
pipeline: docs
depends-on: []
touches: [Documentation/Planning/Decisions/README.md, Documentation/Wiki/Debugging-and-Native-AOT.md, Documentation/Documentation.projitems]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-264 — Decide and document how Snip meets NuGet debugging and Native AOT requirements

## Goal

An ADR and a developer guide state how Snip meets the NuGet-debugging and Native AOT requirement, so the build, packaging, release and test tasks that follow have one design to implement.

## Context

Requirement (Stewart, 2026-12-17, verbatim summary; the other tasks of this set cite "BL-REQ" meaning this text):

1. AOT compatibility: library projects set `<IsAotCompatible>true</IsAotCompatible>`; consumable by `PublishAot=true` apps; AOT/trim warnings are release-blocking; no Reflection.Emit, runtime codegen, dynamic assembly loading, unnecessary reflection, or AOT-incompatible dependencies; prefer static typing, source generators, explicit serialization metadata.
2. Preserve source debugging: portable PDBs for managed NuGet assemblies; Source Link; deterministic compilation; repository metadata; symbol packages (.snupkg); release debugging. AOT must not disable debug info.
3. Native AOT publishing only where a project produces a native binary (`PublishAot` during `dotnet publish`; never assume build/pack produce native code; never enable `PublishAot` on ordinary libraries).
4. Native debug symbols for every released AOT binary: keep them (platform format: Windows .pdb, Linux .dbg, macOS .dSYM), never strip without an independently available symbol artifact; support native source-level debugging and disassembly.
5. NuGet distribution: managed packages ship .nupkg + .snupkg with Source Link; packages holding native binaries use RIDs, preserve platform symbols, document supported OS/arch, validate native loading; do not claim managed API compatibility without a tested managed wrapper.
6. AOT validation: a separate consumer app referencing the generated NuGet package, published with `dotnet publish -c Release -r <rid> -p:PublishAot=true`; validate compile succeeds, no unexpected AOT/trim warnings, it runs, the library works, native symbols match the binary, disassembly available, source-level debugging where supported.
7. Dual debugging validation, two independent tests: A) managed consumer (NuGet symbol loading, Source Link, stepping, breakpoints, managed disassembly); B) Native AOT consumer (native compile, run, native symbol loading, native disassembly, source-level where supported). A never substitutes for B.
8. Release gate: no NuGet release unless managed debugging works, Source Link works, AOT compatibility verified, AOT consumer publish succeeds, AOT warnings resolved, release symbols preserved, disassembly available.
9. Policy: shared MSBuild config; do not force native publication for ordinary libraries; preserve public API and Release optimizations; no runtime dependencies added for debugging; document AOT limitations.

Deliverables: build config; NuGet packaging config; AOT compatibility validation; Native AOT consumer integration test; managed debugging integration test; native debugging validation; developer documentation.

Facts verified on the repository:
- `Directory.Build.props` already sets `IsAotCompatible=true` (about line 48) and errors if a production project overrides it; warnings are errors.
- `.github/workflows/release.yml` builds 6 native-AOT `snip` binaries with `dotnet publish -r <rid>` and packs 15 packages: Snippy.Snip (tool + 6 runtime packs; native AOT off Windows, deliberately managed on Windows so the install is snip.exe, not snip.cmd), Snippy.Snip.Mcp (tool + 6 native AOT runtime packs), Snippy.Snip.Api (one platform-neutral managed package that bundles the Snip libraries it references via `BundledProjectReferencesPrivateAssets=all`). The push step globs `*".$version.nupkg"` and requires exactly 15. v0.1.0-preview.1 is on nuget.org with none of this.
- Nothing configures Source Link, ContinuousIntegrationBuild, EmbedUntrackedSources, IncludeSymbols/SymbolPackageFormat or native symbol artifacts.
- Constraints (root CLAUDE.md): BCL only, the only package is MSTest, so Source Link must come from the .NET SDK's built-in support (no Microsoft.SourceLink.* package: adding a package is Stewart's decision, so if the SDK's support cannot meet the requirement the ADR says so and a Stewart task is filed instead of deciding); `CodeMetricsConfig.txt` is never changed.

Read first: `.claude/skills/task-board/SKILL.md`, ADR-0003, ADR-0004, `.github/workflows/release.yml`, `Directory.Build.props`, the three host projects' `.csproj` files.

## Acceptance criteria

- [x] A new ADR (next free number under `Documentation/Planning/Decisions/`, marked "Decided by Claude under Stewart's delegation", indexed in `Documentation/Planning/Decisions/README.md`) records each decision below, each in its own headed section.
- [x] The ADR states how Source Link is obtained from the .NET SDK alone (named MSBuild properties such as `PublishRepositoryUrl`, `EmbedUntrackedSources`, `ContinuousIntegrationBuild`, `DebugType=portable`, `IncludeSymbols`, `SymbolPackageFormat=snupkg`), after checking the SDK's own documentation for the pinned SDK in `global.json`; if the SDK alone cannot produce Source Link information it says so and `Tasks/Backlog` gains a `-Assignee Stewart` task for the package.
- [x] The ADR classifies all 15 release packages as managed (.nupkg + .snupkg) or native-bearing (RID packs), including the managed Windows snip packs and Snip.Api's bundled libraries (whose PDBs must be in the .snupkg), and says what a "native AOT consumer" means for each of the three package families (Snip.Api: an app that references the package and publishes with `PublishAot=true`; Snip.Console and Snip.Mcp: the released native binary is the artifact, so its publish warnings and symbols are what is validated).
- [x] The ADR names the native symbol artifact per OS (Windows .pdb, Linux .dbg via objcopy --only-keep-debug or the publish output's own, macOS .dSYM) and where each ships (GitHub release assets with SHA256SUMS entries, and whether also inside the runtime packs), and states that no stripping happens without that artifact.
- [x] The ADR lists the release gate checks (requirement item 8) and which task or test enforces each, referring to the task IDs filed alongside this one.
- [x] `Documentation/Wiki/Debugging-and-Native-AOT.md` exists (check how other Wiki pages are named and linked and follow that; add it to `Documentation/Documentation.projitems` if pages are listed there) and covers: how to load symbols and Source Link for a Snip package, how to debug a native AOT binary on each OS, the supported OS/architecture list, and an "AOT limitations" section.
- [x] `dotnet build` is clean and `dotnet test --filter "TestCategory!=Integration"` passes.

## Notes

Docs pipeline: no behaviour change. Other tasks in this set depend on this one; keep the ADR specific enough that they need no further design decisions. Do not edit C#, `Directory.Build.props` or `release.yml` here.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: e544978d e417df7b 3adc5a3d af3f7233 10d4ea99 7f4a3f4d 779790c0.
- 2026-12-17: Delivered ADR-0122 and Documentation/Wiki/Debugging-and-Native-AOT.md. Source Link comes from the SDK alone (checked in SDK 10.0.405), so no Stewart task. Build clean, fast tests green.
- 2026-12-17: Doing -> Done. ADR-0122 and the Debugging-and-Native-AOT wiki guide written; Source Link needs no package.
