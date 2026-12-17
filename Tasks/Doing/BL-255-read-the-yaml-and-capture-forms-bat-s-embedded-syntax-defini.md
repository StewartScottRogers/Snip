---
id: BL-255
title: Read the YAML and capture forms bat's embedded syntax definitions use in Snip.Bat.Syntax
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-105, BL-106, BL-107, BL-136, BL-137]
touches: [Original/Bat/Snip.Bat.Syntax.UnitLibrary/Definitions, Original/Bat/Snip.Bat.Syntax.UnitTests/Definitions]
requirement: none
created: 2026-12-17
completed:
---
# BL-255 — Read the YAML and capture forms bat's embedded syntax definitions use in Snip.Bat.Syntax

## Goal

The Definitions loader reads the YAML and capture forms the embedded .sublime-syntax files use.

## Context

The stash changes SyntaxDefinition.cs, SyntaxDefinitionLoader.cs, YamlInlineReader.cs, YamlSubsetReader.cs, YamlValues.cs and their tests. bat is MIT or Apache-2.0 (Documentation/Product/Upstreams/Bat.md): its own Rust source at tag v0.27.0 may be read and translated, its bundled syntaxes only as ADR-0044 and Bat.md's "Syntaxes" table record. The pinned bat 0.27.0 binary decides the right answer (ADR-0002). BCL only.

## Acceptance criteria

- [ ] Unit tests in Snip.Bat.Syntax.UnitTests/Definitions pin multi-line plain and quoted scalars, multi-line flow collections, anchors and aliases, document markers, hidden_file_extensions, and captures that are not a mapping.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.Syntax.UnitLibrary passes every gate.

## Notes

Split from BL-138.
Continues the stashed work of BL-138.
Take only the stash's Definitions files; its Selection files belong to the tasks that follow.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 4bbc1e47 4deda7fa.
