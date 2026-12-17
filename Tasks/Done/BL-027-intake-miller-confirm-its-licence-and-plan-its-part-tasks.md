---
id: BL-027
title: Intake Miller: confirm its licence and plan its part tasks
priority: Normal
assignee: Claude
pipeline: docs
depends-on: [BL-018]
touches: [Original/Miller/Snip.Miller.UnitLibrary/CLAUDE.md, Documentation/Product/Upstreams/Miller.md]
requirement: none
created: 2026-12-16
completed: 2026-12-17
---
# BL-027 — Intake Miller: confirm its licence and plan its part tasks

## Goal

Miller's licence and behaviour inventory are recorded and its part tasks are on the board, one per part library in Original/Miller/.

## Context

ADR-0003, ADR-0004. Pinned at v6.24.0 in UpstreamVersions.json; GitHub's licence detection: not asserted by GitHub. Starts after milestone 1 (ADR-0005). File the part tasks with /task-plan, each touching only its own Snip.Miller.<Part> projects so they run in parallel.

## Acceptance criteria

- [x] `Original/Miller/Snip.Miller.UnitLibrary/CLAUDE.md` names the licence found at v6.24.0, the attribution Snip ships, and whether the port may read source.
- [x] `Documentation/Product/Upstreams/Miller.md` inventories options, exit codes and environment variables measured from the pinned binary.
- [x] One Backlog task exists per part library in Original/Miller/, plus one task wiring Snip.Miller.UnitLibrary.

## Notes

- Licence confirmed from LICENSE.txt at tag v6.24.0 (raw.githubusercontent.com): BSD-2-Clause, Copyright (c) 2015- John Kerl; no LICENSE or NOTICE file (both 404). Source may be read and translated. Attribution and scope in Snip.Miller.UnitLibrary/CLAUDE.md.
- Measured with the pinned mlr.exe 6.24.0 (Windows x64): every error measured exits 1, success (including no records out) 0; the DSL has no exit statement. Flags from mlr help flags by section; 74 verbs, 266 functions, keywords; env vars MLRRC, HOME, MLR_*_COLOR, NO_COLOR, MLR_NO_SHELL, MLR_ERRORS_JSON, TZ. On Windows the binary has no time-zone database (TZ and strftime_local give wrong or (error) results), noted for the Functions task.
- Decision: the parts had no shared record type, so a tenth part, Snip.Miller.Records, holds values, records and the verb contract (ADR-0074); its task BL-178 goes first.
- Default taken: the first port covers the verbs the four Verbs libraries name plus put and filter, and the formats Snip.Miller.Formats names; the wiring task BL-176 files a planning task for the other 48 verbs and the YAML, DCF, recutils, USV, box and gen formats.
- Filed: BL-178 Records, BL-167 Options, BL-168 Formats, BL-169 Verbs.Basic, BL-170 Verbs.Reshape, BL-171 Verbs.Stats, BL-172 Verbs.Join, BL-173 Dsl.Parser, BL-174 Dsl.Functions, BL-175 Dsl.Evaluator (after 166, 173, 174), BL-176 wiring Snip.Miller.UnitLibrary (after all), BL-177 differential tests (after 176). The harness already knows SNIP_UPSTREAM_MILLER.
- dotnet build clean, fast tests green (50 test projects, none failed).

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 9a184ffb e22f2dc0 3feeedc4.
- 2026-12-17: Doing -> Done. Miller licence (BSD-2-Clause) and attribution recorded, behaviour inventoried from mlr 6.24.0, part tasks BL-178..BL-177 filed
