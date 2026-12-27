---
id: BL-520
title: Add differential cases for csvsql, sql2csv, csvpy and duff's untested options
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-513]
touches: [Conformance/Csvkit/Snip.Conformance.Csvkit.IntegrationTests, Conformance/Duff/Snip.Conformance.Duff.IntegrationTests, Documentation/Product/Upstreams/Duff.md]
lane: no
requirement: none
created: 2026-12-22
completed: 2026-12-27
---
# BL-520 — Add differential cases for csvsql, sql2csv, csvpy and duff's untested options

## Goal

Every csvkit tool, and every duff option that needs no terminal, has at least one differential case that passes in the container.

## Context

`Sandbox/upstream-containers/Test-CsvkitAndDuff.ps1` runs both suites against the real upstreams (ADR-0195), but no case covers csvsql, sql2csv or csvpy, nor duff's `-H`, `-L`, `-P`, `-p`, `-l` and `-q`. A hand-run comparison under BL-513 found these equal: `csvsql p.csv`, `csvsql --query` with a join, a sum and an unknown table, `csvsql --db sqlite:///x.db --insert` then `sql2csv`, `sql2csv --query 'selec'`, `csvpy -h`, and duff with each option above, so these are regression cases. `FixtureTreeBuilder` makes no links; `-H`, `-L`, `-P` and `-p` need them, so make the links in the duff test or add them to the builder as a task of its own. The image's SQLite is 3.46.1 and the port follows 3.50.4: avoid cases that depend on it. The postgresql and mysql dialects are BL-328. Interactive only: a lane has no Docker.

## Acceptance criteria

- [x] csvsql, sql2csv and csvpy each have a differential test class in Conformance/Csvkit, and `Test-CsvkitAndDuff.ps1` exits 0 with them.
- [x] duff's `-H`, `-L`, `-P`, `-p`, `-l` and `-q` each have a differential case in Conformance/Duff, and the same run passes them.

## Notes

- 2026-12-27: `Test-CsvkitAndDuff.ps1` exited 0: Csvkit 174 passed, Duff 106 passed, none skipped. Every new case matched the upstream, so no port code changed.
- csvpy is compared only where no Python shell starts (ADR-0153). The database `csvsql` writes is read back with `sql2csv`, not compared byte for byte.
- The duff link cases make their links in a process runner of their own, so the harness is unchanged.
- duff 0.5.2 passes over a link to a directory without a word under every option; `Duff.md` said otherwise and is corrected (added to `touches`).

## Log

- 2026-12-22: Created.
- 2026-12-27: Backlog -> Doing. Criteria at claim: 8bcb57c3 c3fb96ae.
- 2026-12-27: Doing -> Done. Differential cases added for csvsql, sql2csv, csvpy and duff's -H, -L, -P, -p, -l and -q; all match in the container
