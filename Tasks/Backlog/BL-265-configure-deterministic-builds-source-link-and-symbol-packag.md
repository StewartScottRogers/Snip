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
completed:
---
# BL-265 — Configure deterministic builds, Source Link and symbol packages for the NuGet packages

## Goal

`dotnet pack -c Release` of every shipped managed project produces a deterministic .nupkg with a portable PDB, Source Link information and repository metadata, plus a matching .snupkg, with no change to Release optimisations or public API.

## Context

Delivers requirement items 2, 3 and 9 of BL-264's Context (the full requirement text) as decided by BL-264's ADR. Read that ADR first and follow it; where it is silent, use the .NET SDK's built-in Source Link support only (no package; CLAUDE.md "BCL first").

Where: `Directory.Build.props` (shared MSBuild). Today it sets `IsAotCompatible=true` and fails if a production project overrides it; keep that. Nothing yet sets Source Link, deterministic builds, `EmbedUntrackedSources`, symbol packages or repository metadata. Pack projects: `Hosts/Snip/Snip.Console`, `Hosts/Mcp/Snip.Mcp`, `Hosts/Api/Snip.Api` (see the pack steps in `.github/workflows/release.yml` for the exact commands). Properties to apply to the pack projects only (not tests): `DebugType=portable`, `IncludeSymbols=true`, `SymbolPackageFormat=snupkg`, `PublishRepositoryUrl=true`, `EmbedUntrackedSources=true`, `RepositoryUrl`, `RepositoryType=git`, `ContinuousIntegrationBuild=true` when `CI`/`GITHUB_ACTIONS` is set. Never set `PublishAot` here: only the release workflow's `dotnet publish` of a binary does that (requirement item 3). Do not touch the RID-specific runtime-pack projects' native behaviour.

## Acceptance criteria

- [ ] `Directory.Build.props` sets the properties above for the pack projects only, with a comment naming BL-264's ADR; `PublishAot` appears nowhere in `Directory.Build.props`.
- [ ] `Test-PackageSymbols.ps1` exists at the repository root. Given a folder of packages it fails (non-zero exit, a message naming the file) for any managed .nupkg without a sibling .snupkg, for any managed assembly whose embedded or .snupkg PDB id does not match the assembly's debug directory, and for any PDB whose Source Link custom debug information (GUID CC110556-A091-4D38-9FEC-25AB9A351A6A, read with `System.Reflection.Metadata` loaded via `Add-Type`/assembly load, no package) lacks a `https://raw.githubusercontent.com/` URL.
- [ ] `dotnet pack Hosts/Api/Snip.Api -c Release -p:ContinuousIntegrationBuild=true -o <empty temp dir>` yields `Snippy.Snip.Api.<v>.nupkg` and `.snupkg`, and `Test-PackageSymbols.ps1 <temp dir>` exits 0, including the PDBs of the bundled Snip libraries.
- [ ] Packing twice from the same commit gives byte-identical assemblies (compare SHA-256 of the extracted `.dll` files).
- [ ] A Release build still has `Optimize=true` (check `dotnet build -c Release -v:d` or the `.dll` is built without `DebuggableAttribute.DisableOptimizations`), and `dotnet build -warnaserror` is clean for the whole solution.
- [ ] `dotnet test --filter "TestCategory!=Integration"` passes.

## Notes

BCL survey: System.Reflection.Metadata (Source Link blob, PDB id) and System.Reflection.PortableExecutable, used from PowerShell, not shipped code. Tool project names do not matter for the pack projects, check `PackAsTool` ones too. Ignore uncommitted-change effects: a pack from a dirty tree still must pass.

## Log

- 2026-12-17: Created.
