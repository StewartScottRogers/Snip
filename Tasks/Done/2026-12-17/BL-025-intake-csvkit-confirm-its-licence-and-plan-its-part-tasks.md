---
id: BL-025
title: Intake csvkit: confirm its licence and plan its part tasks
priority: Normal
assignee: Claude
pipeline: docs
depends-on: [BL-018]
touches: [Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md, Documentation/Product/Upstreams/Csvkit.md]
requirement: none
created: 2026-12-16
completed: 2026-12-17
---
# BL-025 — Intake csvkit: confirm its licence and plan its part tasks

## Goal

csvkit's licence and behaviour inventory are recorded and its part tasks are on the board, one per part library in Original/Csvkit/.

## Context

ADR-0003, ADR-0004. Pinned at 2.2.0 in UpstreamVersions.json; GitHub's licence detection: MIT. Starts after milestone 1 (ADR-0005). File the part tasks with /task-plan, each touching only its own Snip.Csvkit.<Part> projects so they run in parallel.

## Acceptance criteria

- [x] `Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md` names the licence found at 2.2.0, the attribution Snip ships, and whether the port may read source.
- [x] `Documentation/Product/Upstreams/Csvkit.md` inventories options, exit codes and environment variables measured from the pinned binary.
- [x] One Backlog task exists per part library in Original/Csvkit/, plus one task wiring Snip.Csvkit.UnitLibrary.

## Notes

- Licence: MIT, confirmed from COPYING and setup.py at tag 2.2.0 (source tarball from GitHub, read after the licence); agate 1.14.2 MIT from its COPYING; agate-excel, agate-dbf, agate-sql MIT by GitHub's detection. The port may read and translate csvkit's and agate's source.
- csvkit is a Python package and lanes run no Python, so the inventory in Documentation/Product/Upstreams/Csvkit.md is read from the 2.2.0 source (argparse definitions, argparser.error and sys.exit calls, os.getenv) rather than measured from a binary. Oracle pinned as csvkit 2.2.0 + agate 1.14.2 + CPython 3.14 in ADR-0066 (as ADR-0032 did for duff). Invocation decided in ADR-0067: snip csv <tool> with the tool's own name.
- Shared code every tool needs has no project yet, so two new part libraries are planned: Snip.Csvkit.Agate (BL-140 CSV reader/writer/sniffer, BL-141 type inference) and Snip.Csvkit.Arguments (BL-142 argparse, BL-143 common options and column identifiers), each split into disjoint subfolders.
- Part tasks, one per part library in Original/Csvkit/: BL-144 csvclean, BL-145 csvcut, BL-146 csvformat, BL-147 csvgrep, BL-148 csvstack, BL-149 csvjoin, BL-150 csvjson, BL-151 csvlook, BL-152 csvsort, BL-153 csvstat, BL-154 and BL-155 in2csv (text formats; xls/xlsx/dbf); BL-156 wires Snip.Csvkit.UnitLibrary; BL-157 differential tests; BL-158 plans csvsql, sql2csv and csvpy, which have no part library yet.
- Build clean and fast tests green (docs-only change).

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 3d604c4d 6cf15ae8 97481aef.
- 2026-12-17: Doing -> Done. csvkit 2.2.0's MIT licence, source-read inventory, ADR-0066/0067 and part tasks BL-140..BL-158 are recorded
