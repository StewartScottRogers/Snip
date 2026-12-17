---
id: BL-136
title: Import bat's licensed 01_Packages syntax definitions with patches as embedded resources in Snip.Bat.Syntax
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-105, BL-106, BL-107]
touches: [Original/Bat/Snip.Bat.Syntax.UnitLibrary/Assets/Packages, Original/Bat/Snip.Bat.Syntax.UnitLibrary/Assets/Acknowledgements, Original/Bat/Snip.Bat.Syntax.UnitLibrary/Assets/Import-BatSyntaxes.ps1, Original/Bat/Snip.Bat.Syntax.UnitLibrary/Snip.Bat.Syntax.UnitLibrary.csproj, Original/Bat/Snip.Bat.Syntax.UnitTests/Assets, Documentation/Product/Upstreams/Bat.md]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-136 — Import bat's licensed 01_Packages syntax definitions with patches as embedded resources in Snip.Bat.Syntax

## Goal

Snip.Bat.Syntax embeds, as manifest resources, every .sublime-syntax file bat 0.27.0 takes from its 01_Packages submodule (sublimehq/Packages at 759d6eed9b4beed87e602a23303a121c3a6c2fb3) that Bat.md marks Embed yes, with bat's assets/patches applied, and their licence notices in an acknowledgements resource.

## Context

bat is MIT or Apache-2.0 (Documentation/Product/Upstreams/Bat.md, BL-024): its own Rust source at tag v0.27.0 (commit a1a7917e6bdceb8ba0563254b339935df914c9db) may be read and translated, but its bundled syntaxes only after each one's licence is recorded (ADR-0044); Bat.md's "Syntaxes" table records each, with the source repository and the commit v0.27.0 pins. The pinned bat 0.27.0 binary decides the right answer (ADR-0002): measure before pinning (Get-UpstreamBinaries.ps1). BCL only. Scope is bat with standard output not a terminal (ADR-0044, Original/Bat/Snip.Bat.UnitLibrary/CLAUDE.md). The definitions are read by the existing Definitions/SyntaxDefinitionLoader (SyntaxDefinitionLoader.Load(text, fallbackName) returns a SyntaxDefinition with Name, Scope, FileExtensions, FirstLineMatch, Hidden). Split from BL-108.
Write Assets/Import-BatSyntaxes.ps1 (PowerShell, gh api, never Python) to fetch the files at the pinned commits and apply bat's patches, so BL-137 reuses it for 02_Extra. 01_Packages' LICENSE covers every file except those with their own licence text or a -license file beside them: record each such exception as its own row in Bat.md (a whole new row) and leave out any with no licence. The csproj embeds Assets/**/*.sublime-syntax with a glob, so BL-137 adds files without touching it. Resources are read only with GetManifestResourceStream (AOT-safe).

## Acceptance criteria

- [x] Every 01_Packages .sublime-syntax file bat 0.27.0 builds into its syntax set and Bat.md marks Embed yes is under Assets/Packages, byte for byte the pinned commit's file with bat's patch applied where one exists, and is a manifest resource of the built assembly, pinned by a unit test that counts and names them.
- [x] Assets/Acknowledgements holds the 01_Packages licence text and every exception's licence, embedded as a resource.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.Syntax.UnitLibrary passes every gate.

## Notes

- Plan: Assets/Import-BatSyntaxes.ps1 (gh api git/blobs, blob SHA-1 checked; bat v0.27.0 patches applied with git apply -p0 --unidiff-zero, needed for Rust's zero-context hunk at an offset) imported all 85 .sublime-syntax files of sublimehq/Packages at 759d6eed; 10 of bat's patches apply to them. Decisions in ADR-0069.
- Licence exceptions found: Rust/LICENSE.txt (MIT), and MIT headers in C#/C#.sublime-syntax and YAML/YAML.sublime-syntax; all embeddable, so nothing left out. Each recorded as its own Bat.md row (touches widened to Documentation/Product/Upstreams/Bat.md: the task's Context requires those rows; no Doing task names it). Header notices hand-written to Assets/Acknowledgements/01_Packages/<folder>/<file>-license.txt.
- Resources are named Assets/<path with forward slashes> (explicit LogicalName); Assets/Packages and Assets/Acknowledgements carry '* -text' .gitattributes so autocrlf checkouts keep upstream bytes.
- Assets/EmbeddedPackagesSyntaxesTests pins the 85 names, one SHA-256 over their bytes, the Rust patch, and the 4 acknowledgement resources. Build clean, fast tests green, Measure-CodeQuality -Library Snip.Bat.Syntax.UnitLibrary: 0 failing members.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 4fcbe3bb 4219799c 4deda7fa.
- 2026-12-17: Doing -> Done. Snip.Bat.Syntax embeds bat 0.27.0's 85 patched 01_Packages syntaxes and their licences as manifest resources
