---
id: BL-266
title: Ship native debug symbols and symbol packages from the release workflow
priority: High
assignee: Claude
pipeline: direct
depends-on: [BL-264, BL-265]
touches: [.github/workflows/release.yml]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-266 — Ship native debug symbols and symbol packages from the release workflow

## Goal

The release workflow publishes every package with its .snupkg and ships a native debug-symbol artifact for each of the 12 native AOT binaries (snip and snip-mcp, six RIDs) without stripping them away.

## Context

Delivers requirement items 4 and 5 (full text in BL-264's Context) as decided by BL-264's ADR; build config comes from BL-265. Edit `.github/workflows/release.yml` (not an audit path). Today it builds 6 native-AOT `snip` binaries with `dotnet publish -r <rid>`, packs 15 packages and the push step globs `*".$version.nupkg"` and requires exactly 15. Also look at how it creates release assets, `SHA256SUMS` and `resources.json` (find them with grep) and extend those, not replace.

Per the ADR: Windows keeps the `.pdb`, Linux gets a separate `.dbg` (objcopy --only-keep-debug, then `--add-gnu-debuglink`, keeping the binary's build-id) only if the publish output does not already provide one, macOS gets a `.dSYM` (dsymutil). `StripSymbols` must not be set to remove symbols without the separate artifact. Package native symbols as the ADR decides.

## Acceptance criteria

- [x] After the pack step, the workflow runs `Test-PackageSymbols.ps1` (from BL-265) on the package folder and fails the job when it exits non-zero.
- [x] The nupkg count check still requires exactly 15 `.nupkg` (it must not count `.snupkg` files) and a new check requires one `.snupkg` per managed package named by the ADR; a unit-style script test or a dry run documented in Notes shows both checks on a sample folder.
- [x] The push step pushes the `.snupkg` files to nuget.org (the NuGet symbol server accepts them with the same key) after their `.nupkg`.
- [x] For each of the 12 native binaries the job uploads the platform symbol file (`.pdb`, `.dbg` or `.dSYM` zipped) as a release asset next to it, and `SHA256SUMS` and `resources.json` list them.
- [x] No step strips a published binary unless the matching symbol file was produced first (the YAML shows the order).
- [x] The workflow YAML is valid: `actionlint .github/workflows/release.yml` exits 0 if actionlint is installed, otherwise the Log states the read-through (no tabs, consistent indentation, every new step has a `name` and a `run` or `uses`); `dotnet build` is clean.

## Notes

Cannot run the real workflow locally; the acceptance checks are on the file's content and on helper scripts it calls (put new logic in a script under the repository root or `DarkFactory/`-style location and call it, so it can be tested). If the helper script is new, give it a Pester-free `-SelfTest` switch like the other scripts here.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: d8980b84 6acab19e 5a63e892 b668b626 94e07776 e8f8df57.
- 2026-12-17: Measured on win-x64 (SDK 10.0.405, ILCompiler targets read in the NuGet cache). `dotnet publish Hosts/Snip/Snip.Console -c Release -r win-x64 -o publish` leaves the native snip.pdb (20.5 MB, MSF; ILCompiler's `_CopyAotSymbols` replaces the managed one) beside snip.exe; `dotnet pack Hosts/Mcp/Snip.Mcp -r win-x64 -p:PublishAot=true` publishes into `Hosts/Mcp/Snip.Mcp/bin/Release/net10.0/win-x64/publish` with Snip.Mcp.exe and its native Snip.Mcp.pdb (the same pdb is also inside that .nupkg, as before this task). Each exe's CodeView GUID is in its pdb. Off Windows the same targets write `<name>.dbg` (objcopy --only-keep-debug, strip, --add-gnu-debuglink) or the `<name>.dSYM` bundle (dsymutil, then strip) and copy it to the publish folder: read, not run.
- 2026-12-17: Measured `dotnet nuget push` (10.0.405) against a local V3 feed serving PackagePublish/2.0.0 and SymbolPackagePublish/4.9.0, as nuget.org does: pushing a .nupkg also PUTs its sibling .snupkg to the symbol endpoint with the same key; `--no-symbols` stops that; pushing a .snupkg path PUTs it to the symbol endpoint; but when the .nupkg answers 409 under --skip-duplicate the sibling .snupkg is not pushed at all. So the push step pushes each .nupkg with --no-symbols, then each .snupkg on its own: exactly once, after the .nupkg, and retried by a rerun.
- 2026-12-17: Implemented. release.yml: publish (6) writes `snip-<rid>-symbols.zip|tar.gz` right after Publish and uploads it with the archive; pack-mcp (6 RIDs) writes `Snippy.Snip.Mcp.<rid>-symbols.zip|tar.gz`, pack-tool (linux/osx) `Snippy.Snip.<rid>-symbols.tar.gz`, both checking the package holds the very binary that was published; pack-tool and pack-libraries upload their .snupkg; describe works out the version, widens SHA256SUMS (`snip-* *.nupkg *.snupkg Snippy.*-symbols.*`), runs `Test-ReleaseFiles.ps1` (exactly 15 .nupkg, 3 .snupkg, 16 symbol assets, 6 archives, all in SHA256SUMS) and `pwsh Test-PackageSymbols.ps1 dist`; release adds a symbols sentence to the preview and tag notes; push requires 15 .nupkg and 3 .snupkg. No step strips a binary; ILCompiler strips only after writing the symbols, and the job fails before packaging when they are missing. New `.github/release/Save-NativeSymbols.ps1` (-SelfTest, 13 cases) and `Test-ReleaseFiles.ps1` (-SelfTest, 12 cases, among them 14 and 16 .nupkg, 3 .snupkg beside 15 .nupkg, missing and unexpected .snupkg); New-ResourcesJson.ps1 gains kinds `symbol-package` and `debug-symbols` (neither script had a self-test). Beyond `touches`: the two new scripts, New-ResourcesJson.ps1, and the kind lists in DOWNLOAD.md, llms.txt and .github/site/download/index.html.template.
- 2026-12-17: Verified locally (win-x64, the workflow's command lines): both self-tests pass under pwsh and Windows PowerShell; Save-NativeSymbols on the real publish and pack outputs wrote snip-win-x64-symbols.zip (snip.pdb) and Snippy.Snip.Mcp.win-x64-symbols.zip (Snip.Mcp.pdb) and failed on a package that does not hold the binary; a dist of the real win-x64 files plus labelled stand-ins for the other RIDs passed the workflow's sha256sum line, Test-ReleaseFiles (ok, 15/3/16/6), Test-PackageSymbols (ok Api 78, win-x64 77; native and pointer packages skipped), New-ResourcesJson (41 files: 16 debug-symbols, 3 symbol-package) and Test-ResourcesJson; dropping a .snupkg failed both checks; the push step's bash globs give 15 and 3. actionlint is not installed: release.yml parsed with a YAML library already on this machine (no errors, no duplicate keys), and was read through: no tabs, consistent two-space indentation, every new step has a name and one run. Verified only by reading: the Linux .dbg and macOS .dSYM paths and formats (no Linux or macOS machine here), the osx-x64 cross-build's .dSYM, upload-artifact flattening of the multi-line paths, gh's --notes with --generate-notes, and the real nuget.org symbol push with the trusted-publishing key. BL-268 matches each symbol file to its binary by id.
- 2026-12-17: Build: `dotnet build -warnaserror` 0 warnings, 0 errors; fast tests (`dotnet test --filter "TestCategory!=Integration"`) green, 66 test assemblies passed, none failed.
- 2026-12-17: Doing -> Done. Release ships .snupkg and 16 native symbol assets, checks them in describe, and pushes symbols to nuget.org once on a tag; verified on win-x64, the rest by reading.
