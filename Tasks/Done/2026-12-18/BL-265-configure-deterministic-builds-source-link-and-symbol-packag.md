---
id: BL-265
title: Configure deterministic builds, Source Link and symbol packages for the NuGet packages
priority: High
assignee: Claude
pipeline: direct
depends-on: [BL-264]
touches: [Directory.Build.props, Test-PackageSymbols.ps1]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-265 — Configure deterministic builds, Source Link and symbol packages for the NuGet packages

## Goal

`dotnet pack -c Release` of every shipped managed project produces a deterministic .nupkg with a portable PDB, Source Link information and repository metadata, plus a matching .snupkg, with no change to Release optimisations or public API.

## Context

Delivers requirement items 2, 3 and 9 of BL-264's Context (the full requirement text) as decided by BL-264's ADR. Read that ADR first and follow it; where it is silent, use the .NET SDK's built-in Source Link support only (no package; CLAUDE.md "BCL first").

Where: `Directory.Build.props` (shared MSBuild). Today it sets `IsAotCompatible=true` and fails if a production project overrides it; keep that. Nothing yet sets Source Link, deterministic builds, `EmbedUntrackedSources`, symbol packages or repository metadata. Pack projects: `Hosts/Snip/Snip.Console`, `Hosts/Mcp/Snip.Mcp`, `Hosts/Api/Snip.Api` (see the pack steps in `.github/workflows/release.yml` for the exact commands). Properties to apply to the pack projects only (not tests): `DebugType=portable`, `IncludeSymbols=true`, `SymbolPackageFormat=snupkg`, `PublishRepositoryUrl=true`, `EmbedUntrackedSources=true`, `RepositoryUrl`, `RepositoryType=git`, `ContinuousIntegrationBuild=true` when `CI`/`GITHUB_ACTIONS` is set. Never set `PublishAot` here: only the release workflow's `dotnet publish` of a binary does that (requirement item 3). Do not touch the RID-specific runtime-pack projects' native behaviour.

## Acceptance criteria

- [x] `Directory.Build.props` sets the properties above for the pack projects only, with a comment naming BL-264's ADR; `PublishAot` appears nowhere in `Directory.Build.props`.
- [x] `Test-PackageSymbols.ps1` exists at the repository root. Given a folder of packages it fails (non-zero exit, a message naming the file) for any managed .nupkg without a sibling .snupkg, for any managed assembly whose embedded or .snupkg PDB id does not match the assembly's debug directory, and for any PDB whose Source Link custom debug information (GUID CC110556-A091-4D38-9FEC-25AB9A351A6A, read with `System.Reflection.Metadata` loaded via `Add-Type`/assembly load, no package) lacks a `https://raw.githubusercontent.com/` URL.
- [x] `dotnet pack Hosts/Api/Snip.Api -c Release -p:ContinuousIntegrationBuild=true -o <empty temp dir>` yields `Snippy.Snip.Api.<v>.nupkg` and `.snupkg`, and `Test-PackageSymbols.ps1 <temp dir>` exits 0, including the PDBs of the bundled Snip libraries.
- [x] Packing twice from the same commit gives byte-identical assemblies (compare SHA-256 of the extracted `.dll` files).
- [x] A Release build still has `Optimize=true` (check `dotnet build -c Release -v:d` or the `.dll` is built without `DebuggableAttribute.DisableOptimizations`), and `dotnet build -warnaserror` is clean for the whole solution.
- [x] `dotnet test --filter "TestCategory!=Integration"` passes.

## Notes

BCL survey: System.Reflection.Metadata (Source Link blob, PDB id) and System.Reflection.PortableExecutable, used from PowerShell, not shipped code. Tool project names do not matter for the pack projects, check `PackAsTool` ones too. Ignore uncommitted-change effects: a pack from a dirty tree still must pass.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 623ec16f 0ed358f0 dfc11074 821c35d0 07b3fa27 d5014e4f.
- 2026-12-17: Configured. `Directory.Build.props` (comments name ADR-0122, the ADR BL-264 wrote): every production project (never a test) gets `DebugType=portable`, `Deterministic`, `EmbedUntrackedSources` and `ContinuousIntegrationBuild` when `GITHUB_ACTIONS` is `true`; ADR-0122 puts these on every production project because the Snip libraries' assemblies and PDBs are what the packages ship, so they are compile settings of the packed code. The pack projects alone (Snip.Api, Snip.Console, Snip.Mcp) get `RepositoryUrl`, `RepositoryType=git`, `PublishRepositoryUrl`, `IncludeSymbols`, `SymbolPackageFormat=snupkg`; their duplicate `RepositoryUrl`/`RepositoryType` lines left the three host .csproj files (ADR-0122 Consequences names them). `PublishAot` appears nowhere in the props. Source Link is the SDK's own (no package).
- 2026-12-17: Measured with release.yml's command lines on win-x64. Snippy.Snip.Api (`-p:BundledProjectReferencesPrivateAssets=all`): before the fix its .snupkg held only Snip.Api.pdb; ReferenceCopyLocalPaths carries no project PDBs, so the props target `AddReferencedProjectSymbols` (hooked on `TargetsForTfmSpecificDebugSymbolsInPackage`) adds each bundled .dll's sibling .pdb: now 78 .dll in the .nupkg, 78 .pdb in the .snupkg. Snippy.Snip `any` and Snippy.Snip.Mcp `any`: pointer packages with no assembly; with IncludeSymbols on, `dotnet pack` failed NU5017 (empty symbol package), so target `OmitSymbolsWithoutManagedCode` turns symbols off for a PackAsTool pack with no RID or a self-contained (native AOT) RID: they produce a .nupkg only, as ADR-0122 allows. Snippy.Snip.win-x64 (managed flags): tool packs set IncludeBuildOutput=false, so the SDK symbol hook never runs and the .snupkg takes the PDBs in the publish folder; Snip.Console's `AllowedReferenceRelatedFileExtensions=.none` kept the libraries' PDBs out (only snip.pdb), so it is now `.pdb` (the .xml docs stay out): 77 managed assemblies (R2R), 77 PDBs, all match. Snippy.Snip.Mcp.win-x64 (native AOT): .nupkg only, holding Snip.Mcp.exe and its native Snip.Mcp.pdb (already inside before this task, as are the libraries' IL PDBs and .xml); native symbols as release assets are BL-266's. Native AOT link needed the VS Installer folder (vswhere.exe) on PATH on this machine.
- 2026-12-17: Verified. `Test-PackageSymbols.ps1 -SelfTest`: 10 of 10 cases pass. On the five packages: ok Snippy.Snip.Api (78) and Snippy.Snip.win-x64 (77), skip the two pointers and the native Mcp pack, exit 0. `dotnet pack Hosts/Api/Snip.Api -c Release -p:ContinuousIntegrationBuild=true -o <empty>` gives .nupkg and .snupkg, check exits 0, Source Link maps `/_/*` to `https://raw.githubusercontent.com/StewartScottRogers/Snip/<commit>/*` and a mapped file fetched 200. Two `--no-incremental` rebuilds and packs: 78 .dll and 78 .pdb SHA-256 identical. `Optimize=true` in Release for Snip.Api, Snip.Walk, Snip.Console, Snip.Mcp; no packed .dll has DisableOptimizations. `dotnet build -warnaserror` clean; fast tests green (66 test assemblies, 0 failed). `dotnet format --verify-no-changes` reports whitespace and final-newline findings only in six .cs files this task does not touch (Csvkit Agate ParseDateTimeContext and ParseDateTimeLocale, Eza OklabGradient, Fd FileTypeValueParser, Miller ReaderSettings and TsvRecordReader), already on work/dark-factory; left for their owners.
- 2026-12-17: For BL-266 (release.yml is not changed here): pack-library and the Windows pack-tool jobs now write a .snupkg beside the .nupkg, but their upload-artifact steps take only *.nupkg, and the describe job's SHA256SUMS glob does not list .snupkg; `Test-PackageSymbols.ps1 <folder>` (pwsh) is the check to run on the collected packages. This task also changed Hosts/Api/Snip.Api, Hosts/Mcp/Snip.Mcp and Hosts/Snip/Snip.Console .csproj files (named in ADR-0122 Consequences), beyond its touches line.
- 2026-12-17: Doing -> Done. Source Link, deterministic builds and .snupkg packages configured and measured; Test-PackageSymbols.ps1 passes on every pack shape.
