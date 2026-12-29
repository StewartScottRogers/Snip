---
id: BL-1018
title: Snip.Mcp: an empty standardInput given in a call is taken as none, so a search reads the working folder
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Hosts/Mcp, Documentation/Planning/Decisions, Original/Ripgrep/Snip.Ripgrep.UnitLibrary/RipgrepEnvironment.cs]
requirement: none
created: 2026-12-29
completed: 2026-12-29
---
# BL-1018 — Snip.Mcp: an empty standardInput given in a call is taken as none, so a search reads the working folder

## Goal

A `snip_search` call that gives `"standardInput": ""` searches that empty input and exits 1, as `snip search` does with empty input piped in.

## Context

Found beside BL-1017, which fixed the same report from Snippy for the .NET API (ADR-0581). `SnipToolArguments` makes a
left-out `standardInput` and a given `""` the same empty `StringReader`. Give the command a `PipedTextReader`
(`Snip.Command.Abstractions`) when the call has the property, and keep the `StringReader` when it has not, so that a call
without it still searches the folder. The schema's "Empty when left out" then needs to say what differs.

## Acceptance criteria

- [x] A unit test shows a `snip_search` call with `"standardInput": ""` ending with exit code 1 and no file read.
- [x] A unit test shows a `snip_search` call without `standardInput` searching the working folder.
- [x] The tool's input schema says what a left-out and an empty `standardInput` each mean.

## Notes

- ADR-0582. A call with `standardInput` gets a `PipedTextReader`; `null` and non-strings stay refused.
- `touches` widened for the ADR and for one doc comment in `RipgrepEnvironment.cs` that said only the .NET API gives a `PipedTextReader`. No task in Doing named either.
- Checked with `SnipToolCatalogueStandardInputTests` and, against the built server, `SnipMcpServerStandardInputTests`.

## Log

- 2026-12-29: Created.
- 2026-12-29: Backlog -> Doing. Criteria at claim: 7615753d d49c0c88 33dcea3e.
- 2026-12-29: Doing -> Done. snip-mcp takes a given empty standardInput as empty piped input, so a search reads no file (ADR-0582).
