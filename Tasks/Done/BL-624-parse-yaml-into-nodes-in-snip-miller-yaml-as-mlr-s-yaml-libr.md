---
id: BL-624
title: Parse YAML into nodes in Snip.Miller.Yaml, as mlr's YAML library does
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-422]
touches: [Original/Miller/Snip.Miller.Yaml.UnitLibrary, Original/Miller/Snip.Miller.Yaml.UnitTests, Snip.slnx, Documentation/Product/Upstreams/Miller.md]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-624 — Parse YAML into nodes in Snip.Miller.Yaml, as mlr's YAML library does

## Goal

A library turns YAML text into a tree of nodes, with the errors and limits of the library mlr 6.24.0 uses.

## Context

See ADR-0233. The base class library has no YAML parser, and a package is not allowed. `Snip.Miller.Yaml` references nothing: it takes text and gives documents of scalar, sequence, mapping and alias nodes, each with its style, tag, anchor and line. Resolving types, aliases and `<<` belongs to BL-625.

First find the YAML module and version in mlr v6.24.0's `go.mod` (its messages are those of go-yaml v3), confirm its licence at that version and record it in `Documentation/Product/Upstreams/Miller.md` (ADR-0003); only then read its source. Keep its notice in the new project's `CLAUDE.md`.

Cover block and flow collections, plain, quoted, literal and folded scalars with their chomping, comments, anchors, tags, directives and several documents. Measured messages: `yaml: line 2: found a tab character that violates indentation`, and `yaml: exceeded max depth of 10000` for 20,000 opening brackets.

Security: the text is untrusted. Depth is limited as above, before .NET's stack runs out, and time grows in line with the input's length.

## Acceptance criteria

- [x] `Documentation/Product/Upstreams/Miller.md` names the YAML module, its version and its licence, with the evidence, and the project's `CLAUDE.md` carries the notice.
- [x] Unit tests cover each construct in Context, with the expected tree checked against `mlr --iyaml --ojson cat` on the same text.
- [x] At least ten malformed inputs give the message the pinned mlr prints after `mlr: `.
- [x] 20,000 opening brackets give the depth error, and a unit test parses a 5 MB document of one long line and one of many lines without a time limit being needed to stop it.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Yaml.UnitLibrary passes every gate.

## Notes

- The module is `go.yaml.in/yaml/v3` v3.0.6 (MIT and Apache-2.0). `YamlDocumentReader(Stream)` gives one top node per document.
  It takes bytes, not text, because the library decodes them itself and reports bytes that are not text.
- For BL-625: nodes may nest 40,000 levels, so walk them without recursion. The Formats readers get a `TextReader` already decoded
  as UTF-8, which turns bad bytes into U+FFFD; mlr reports those, and reads UTF-16.
- Compared with the pinned mlr on 11,500 random texts: one difference, where a text has two mistakes (BL-654). 1,188 of them could not
  be compared fully, mostly because mlr stopped after parsing, on a repeated key or a record that is not a map.
- Time and memory doubled with the length for 23 hostile texts of 1.25, 2.5 and 5 MB.
- The notices file landed from BL-614 without this module: BL-653.

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 206e8960 b69bcd61 6a5f92a3 103b156a 01cd9525.
- 2026-12-23: Doing -> Done. Snip.Miller.Yaml turns YAML into nodes with mlr 6.24.0's messages and limits
