---
id: BL-026
title: Intake jq: confirm its licence and plan its part tasks
priority: Normal
assignee: Claude
pipeline: docs
depends-on: [BL-018]
touches: [Original/Jq/Snip.Jq.UnitLibrary/CLAUDE.md, Documentation/Product/Upstreams/Jq.md]
requirement: none
created: 2026-12-16
completed: 2026-12-17
---
# BL-026 — Intake jq: confirm its licence and plan its part tasks

## Goal

jq's licence and behaviour inventory are recorded and its part tasks are on the board, one per part library in Original/Jq/.

## Context

ADR-0003, ADR-0004. Pinned at jq-1.8.2 in UpstreamVersions.json; GitHub's licence detection: not asserted by GitHub. Starts after milestone 1 (ADR-0005). File the part tasks with /task-plan, each touching only its own Snip.Jq.<Part> projects so they run in parallel.

## Acceptance criteria

- [x] `Original/Jq/Snip.Jq.UnitLibrary/CLAUDE.md` names the licence found at jq-1.8.2, the attribution Snip ships, and whether the port may read source.
- [x] `Documentation/Product/Upstreams/Jq.md` inventories options, exit codes and environment variables measured from the pinned binary.
- [x] One Backlog task exists per part library in Original/Jq/, plus one task wiring Snip.Jq.UnitLibrary.

## Notes

- Licence: jq's own code is MIT ("jq is copyright (C) 2012 Stephen Dolan"), read from COPYING at tag jq-1.8.2. GitHub says NOASSERTION because COPYING also carries the notices of bundled dtoa/g_fmt (Lucent), decNumber (ICU), Heimdal and NetBSD strptime (BSD-2-Clause); the docs are CC BY 3.0. The port may read and translate jq's own C source and src/builtin.jq, not the bundled third-party code (built from the BCL and measurement instead).
- Inventory measured from the pinned jq-1.8.2 jq.exe on Windows: --help verbatim, about 50 command lines with exit codes and stderr, JQ_COLORS, NO_COLOR, HOME/.jq. The Windows build writes CR LF unless -b. jq with no filter and a terminal on standard input waits for input: measure with stdin redirected.
- Decision: a new part library Snip.Jq.Json owns the value model, reader and writer, and each Builtins library references Evaluator and Json (ADR-0081).
- Part tasks filed: BL-210 Json values and reader (new project), BL-211 Json writer, BL-212 Lexer, BL-213 Parser, BL-214 Evaluator core, BL-215 Evaluator modules, BL-216 Builtins.Strings, BL-217 Builtins.Math, BL-218 Builtins.Paths, BL-219 Builtins.Dates, BL-220 Options, BL-221 wiring Snip.Jq.UnitLibrary (with --ai-help), BL-222 differential tests.
- Docs-only change; dotnet build clean and fast tests green.

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 5c7b13ac 9b551cae 6a40a629.
- 2026-12-17: Doing -> Done. jq-1.8.2's MIT licence and attribution, measured inventory, ADR-0081 and part tasks BL-210..BL-222 are recorded
