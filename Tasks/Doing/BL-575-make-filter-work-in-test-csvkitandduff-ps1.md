---
id: BL-575
title: Make -Filter work in Test-CsvkitAndDuff.ps1
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Sandbox/upstream-containers/run-differential-tests.sh]
requirement: none
created: 2026-12-22
completed:
---
# BL-575 — Make -Filter work in Test-CsvkitAndDuff.ps1

## Goal

`Sandbox/upstream-containers/Test-CsvkitAndDuff.ps1 -Filter <filter>` runs only the csvkit and duff differential tests the filter names.

## Context

With any filter the container stops before a test runs: `Set-DifferentialEnvironment.sh: unknown option '--filter'`, then "csvkit or duff is not at the version UpstreamVersions.json pins", exit 1. `run-differential-tests.sh` sources `./Set-DifferentialEnvironment.sh` with no arguments, and bash then gives the sourced script the caller's own (`--filter ...`). Without a filter there are no arguments, so it works. Source it from a function called with no arguments, or save and clear the arguments first. The second message is misleading here: the versions were never checked.

A filter that names only csvkit tests matches none in the duff project; that must not fail the run, and a filter that matches nothing in either project should.

## Acceptance criteria

- [ ] `Test-CsvkitAndDuff.ps1 -Filter "FullyQualifiedName~Csvformat"` runs the csvformat differential tests against csvkit 2.2.0; its test count and exit code are in Notes.
- [ ] With no filter the script still runs both projects; the counts are in Notes.
- [ ] A filter that matches no test in either project exits 1.

## Notes

- Found while comparing BL-260's csvformat `-U 2` with the pinned csvkit.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: ccd9ff4a d607848a 9d5526e5.
