---
id: BL-137
title: Import bat's licensed 02_Extra syntax definitions with patches as embedded resources in Snip.Bat.Syntax
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-105, BL-106, BL-107, BL-136]
touches: [Original/Bat/Snip.Bat.Syntax.UnitLibrary/Assets/Extra, Original/Bat/Snip.Bat.Syntax.UnitLibrary/Assets/Acknowledgements, Original/Bat/Snip.Bat.Syntax.UnitLibrary/Assets/Import-BatSyntaxes.ps1, Original/Bat/Snip.Bat.Syntax.UnitTests/Assets/Extra]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-137 — Import bat's licensed 02_Extra syntax definitions with patches as embedded resources in Snip.Bat.Syntax

## Goal

Snip.Bat.Syntax embeds every 02_Extra syntax definition Bat.md marks Embed yes (submodules and the .sublime-syntax files in bat's own tree), with bat's patches applied, and their licence notices in the acknowledgements resource.

## Context

bat is MIT or Apache-2.0 (Documentation/Product/Upstreams/Bat.md, BL-024): its own Rust source at tag v0.27.0 (commit a1a7917e6bdceb8ba0563254b339935df914c9db) may be read and translated, but its bundled syntaxes only after each one's licence is recorded (ADR-0044); Bat.md's "Syntaxes" table records each, with the source repository and the commit v0.27.0 pins. The pinned bat 0.27.0 binary decides the right answer (ADR-0002): measure before pinning (Get-UpstreamBinaries.ps1). BCL only. Scope is bat with standard output not a terminal (ADR-0044, Original/Bat/Snip.Bat.UnitLibrary/CLAUDE.md). The definitions are read by the existing Definitions/SyntaxDefinitionLoader (SyntaxDefinitionLoader.Load(text, fallbackName) returns a SyntaxDefinition with Name, Scope, FileExtensions, FirstLineMatch, Hidden). Split from BL-108.
Reuse Assets/Import-BatSyntaxes.ps1 and the csproj's Assets/**/*.sublime-syntax glob from BL-136. Where a 02_Extra submodule holds only a .tmLanguage, bat builds from its in-tree .sublime-syntax conversion; embed exactly the files bat 0.27.0 builds into its syntax set. Rows marked Embed no are left out; the differential task lists them in KnownDifferences.txt.

## Acceptance criteria

- [x] Every 02_Extra .sublime-syntax file bat 0.27.0 builds into its syntax set and Bat.md marks Embed yes is under Assets/Extra, byte for byte the pinned file with bat's patch applied where one exists, and is a manifest resource, pinned by a unit test that counts and names them.
- [x] Assets/Acknowledgements holds every embedded 02_Extra asset's licence text, embedded as a resource.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.Syntax.UnitLibrary passes every gate.

## Notes

- Imported with Assets/Import-BatSyntaxes.ps1, run once per Embed-yes 02_Extra submodule of Bat.md (69, Zig from Codeberg) and once for bat's own 02_Extra tree, leaving out the 4 Embed-no in-tree conversions (Assembly (ARM), INI, Racket, Verilog). 121 .sublime-syntax files under Assets/Extra (74 from submodules, 47 of bat's own), 77 licence files under Assets/Acknowledgements/02_Extra (bat's LICENSE-MIT and LICENSE-APACHE for its own files; Gomod's readme.md and Strace's README.md, which state their licence). Assets/Extra/.gitattributes keeps the bytes (* -text). Decisions in ADR-0084.
- Script additions: -PatchRoot, -GitHost codeberg.org, -LicenceFiles, LICENCE and LICENSE-<word> licence names. The two 02_Extra patches (Groff, MediaWiki) applied; Groff's result has the patch's blob hash 6648664.
- Measured against bat 0.27.0: every name bat --list-languages prints is an embedded definition, an Embed-no syntax, or Plain Text; the embedded definitions it does not print are hidden or have no file extensions.
- Five definitions do not load through SyntaxDefinitionLoader yet (CMake line 5, Fish line 180, Julia line 729, MediawikiNG line 1380, cmd-help line 52: YAML subset reader). BL-138 (in Backlog) already requires every embedded definition to load, so no new task was filed.
- Fast tests green, build clean; Measure-CodeQuality.ps1 -Library Snip.Bat.Syntax.UnitLibrary: 0 failing members. No production code changed, so CI on Linux and macOS sees only resource names with forward slashes (platform-neutral).

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 837abc48 946cf393 4deda7fa.
- 2026-12-17: Doing -> Done. Snip.Bat.Syntax embeds bat 0.27.0's 121 licensed 02_Extra syntax definitions, patched, with their 77 licence files
