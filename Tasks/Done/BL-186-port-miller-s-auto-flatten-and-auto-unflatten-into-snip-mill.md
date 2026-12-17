---
id: BL-186
title: Port Miller's auto-flatten and auto-unflatten into Snip.Miller.Formats
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-180, BL-183]
touches: [Original/Miller/Snip.Miller.Formats.UnitLibrary/Flatten, Original/Miller/Snip.Miller.Formats.UnitTests/Flatten]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-186 — Port Miller's auto-flatten and auto-unflatten into Snip.Miller.Formats

## Goal

Snip.Miller.Formats flattens nested maps and arrays for non-JSON output and unflattens them for JSON output with --flatsep, as mlr 6.24.0 does.

## Context

Split from BL-168. Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027): its Go source at tag v6.24.0 (pkg/input, pkg/output) may be read and translated; the pinned mlr 6.24.0 binary (Get-UpstreamBinaries.ps1, mlr.exe) decides the right answer (ADR-0002): measure before pinning output. BCL only. ADR-0075 lays out the parts; values and records come from Snip.Miller.Records (project reference). Bytes in and out through streams; no File access in units. Each format lives in its own subfolder of Snip.Miller.Formats.UnitLibrary and Snip.Miller.Formats.UnitTests so sibling tasks never touch the same file. Build on BL-180's seams and BL-183's JSON values. Cover --flatsep / --oflatsep, empty map and empty array flattening ({} and []), --no-auto-flatten and --no-auto-unflatten, and the rule that unflatten applies only when output is JSON and input is not.

## Acceptance criteria

- [x] Auto-flatten and auto-unflatten each have unit tests with mlr 6.24.0's measured output, including --flatsep and empty maps and arrays.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Formats.UnitLibrary passes every gate.

## Notes

- Added Snip.Miller.Formats.UnitLibrary/Flatten: RecordFlattener (non-JSON output), RecordUnflattener (JSON output from non-JSON input; one instance per run, warns once per field name) and AutoFlattenRule (when each applies), with tests in Snip.Miller.Formats.UnitTests/Flatten. Wiring them into the mlr chain is left to the command hub task that composes readers, verbs and writers; this task's touches stop at the Flatten folders.
- Measured with mlr 6.24.0: --flatsep and --jflatsep set the separator; 6.24.0 does not recognize --oflatsep (exit 1), so nothing here takes it. Flattening numbers array elements from 1 and writes empty maps and arrays as the strings {} and []; a later flattened name replaces an earlier one in its place.
- Unflattening (measured): a scalar in the path is replaced by a map; a path through an array is dropped; the strings {} and [] (in any field, separated or not) become an empty map and array; only base fields named by a separated name turn into arrays when their keys run 1, 2, 3 ... (recursively). 6.24.0 keeps a name that splits into an empty key (.j, k., l..m, .) as it is and warns on stderr once per name per run; that text is pinned.
- Auto-flatten applies for any output but json, jsonl and yaml; auto-unflatten applies for those outputs when the input is neither json (--ijsonl sets json) nor yaml.
- Decision (sensible default): with an empty --flatsep, names split into characters (Go splits into runes), and an empty field name stays as it is; mlr 6.24.0 stops with "Internal coding error" on that empty name, which is not worth reproducing.
- Tests touch no file system, path or process, so they are platform-neutral. Measure-CodeQuality.ps1 -Library Snip.Miller.Formats.UnitLibrary: 0 failing members. Full build clean, fast tests green.
- dotnet format reports a whitespace error in Abstractions/ReaderSettings.cs that predates this task (not in its touches); left alone.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 327bf5be 960668a0.
- 2026-12-17: Doing -> Done. Snip.Miller.Formats flattens nested values for non-JSON output and unflattens them for JSON output with --flatsep, as mlr 6.24.0 does
