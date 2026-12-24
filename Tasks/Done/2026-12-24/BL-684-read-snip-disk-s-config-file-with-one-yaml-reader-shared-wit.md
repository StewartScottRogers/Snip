---
id: BL-684
title: Read snip disk's config file with one YAML reader shared with snip data
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Shared/Yaml, Original/Miller/Snip.Miller.Yaml.UnitLibrary, Original/Miller/Snip.Miller.Yaml.UnitTests, Original/Miller/Snip.Miller.Formats.UnitLibrary, Original/Gdu/Snip.Gdu.Options.UnitLibrary, Original/Gdu/Snip.Gdu.Options.UnitTests, Snip.slnx]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-684 — Read snip disk's config file with one YAML reader shared with snip data

## Goal

`snip disk` reads every config file gdu 6.0.0 reads, with the YAML reader `snip data` has, moved to `Shared/Yaml`.

## Context

Both upstreams use yaml.v3. Snip has two readers: `Snip.Miller.Yaml`, which follows yaml.v3's scanner and parser, and gdu's line-by-line subset (ADR-0123). ADR-0004 forbids gdu to reference Miller's, so the library has to move to `Shared/` first (ADR-0266). Measured on 2026-12-23 while doing BL-669, gdu 6.0.0 takes these files and snip ignores them with an error:

- anchors and aliases: `ignore-dirs: &a [x]` then `ignore-dir-patterns: *a`
- a plain value that starts on the line after its key and goes on over the next: `x:`, `  w`, `  w`

gdu refuses a key of more than 1,024 characters (`yaml: line 2: could not find expected ':'` on line 2), and snip takes it. ADR-0123 lists the other gaps: quoted and flow scalars over several lines, a flow collection as a key, tags, block scalars and more than one document.

yaml.v3 limits how far aliases expand; measure gdu's answer for aliases of aliases under a key it knows before decoding them.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: a config file of ten lines uses none of this, and snip reports what it cannot read. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- `Snip.Yaml.UnitLibrary` is in `Shared/Yaml`, `snip data` and `snip disk` both use it, and `GduYamlReader` and `GduYamlFlowReader` are gone.
- A unit test pins gdu's measured answer for each file shape in Context.
- Every test in `GduYamlReaderTests`, `GduYamlDepthTests` and `YamlLimitTests` still passes with its expected messages unchanged; a test that says it differs from gdu may change to gdu's answer.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each changed library.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): a config file of ten lines uses none of this, and snip reports what it cannot read.
