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
completed:
---
# BL-137 — Import bat's licensed 02_Extra syntax definitions with patches as embedded resources in Snip.Bat.Syntax

## Goal

Snip.Bat.Syntax embeds every 02_Extra syntax definition Bat.md marks Embed yes (submodules and the .sublime-syntax files in bat's own tree), with bat's patches applied, and their licence notices in the acknowledgements resource.

## Context

bat is MIT or Apache-2.0 (Documentation/Product/Upstreams/Bat.md, BL-024): its own Rust source at tag v0.27.0 (commit a1a7917e6bdceb8ba0563254b339935df914c9db) may be read and translated, but its bundled syntaxes only after each one's licence is recorded (ADR-0044); Bat.md's "Syntaxes" table records each, with the source repository and the commit v0.27.0 pins. The pinned bat 0.27.0 binary decides the right answer (ADR-0002): measure before pinning (Get-UpstreamBinaries.ps1). BCL only. Scope is bat with standard output not a terminal (ADR-0044, Original/Bat/Snip.Bat.UnitLibrary/CLAUDE.md). The definitions are read by the existing Definitions/SyntaxDefinitionLoader (SyntaxDefinitionLoader.Load(text, fallbackName) returns a SyntaxDefinition with Name, Scope, FileExtensions, FirstLineMatch, Hidden). Split from BL-108.
Reuse Assets/Import-BatSyntaxes.ps1 and the csproj's Assets/**/*.sublime-syntax glob from BL-136. Where a 02_Extra submodule holds only a .tmLanguage, bat builds from its in-tree .sublime-syntax conversion; embed exactly the files bat 0.27.0 builds into its syntax set. Rows marked Embed no are left out; the differential task lists them in KnownDifferences.txt.

## Acceptance criteria

- [ ] Every 02_Extra .sublime-syntax file bat 0.27.0 builds into its syntax set and Bat.md marks Embed yes is under Assets/Extra, byte for byte the pinned file with bat's patch applied where one exists, and is a manifest resource, pinned by a unit test that counts and names them.
- [ ] Assets/Acknowledgements holds every embedded 02_Extra asset's licence text, embedded as a resource.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.Syntax.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 837abc48 946cf393 4deda7fa.
