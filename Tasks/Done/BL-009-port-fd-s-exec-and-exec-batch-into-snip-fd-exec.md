---
id: BL-009
title: Port fd's --exec and --exec-batch into Snip.Fd.Exec
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-001]
touches: [Snip.Fd.Exec.UnitLibrary, Snip.Fd.Exec.UnitTests]
requirement: none
created: 2026-12-16
completed: 2026-12-16
---
# BL-009 — Port fd's --exec and --exec-batch into Snip.Fd.Exec

## Goal

Snip.Fd.Exec runs a command per result or per batch with fd's placeholders and exit-code rules.

## Context

Behaviour: Documentation/Product/Upstreams/Fd.md (BL-001). Process launch behind an injected seam so units never start a process.

## Acceptance criteria

- [x] Placeholders `{}`, `{/}`, `{//}`, `{.}`, `{/.}` expand as fd does.
- [x] The combined exit code follows fd's rule; Measure-CodeQuality.ps1 passes.

## Notes

- Measured on the pinned fd 10.5.2 (Windows) and recorded in ADR-0017: placeholder expansion, `{{`/`}}` escapes, the appended `{}`, batch template refusal (fd's usage message, exit 2), `-x` stop-at-first-failure per path, `-X` running every command per batch, and fd's exit rule (0 when all commands exit 0, otherwise 1; `-x cmd /c exit 3` exits 1).
- Platform answers: `FdPathSyntax` names the separators, so the Windows and Unix placeholder results are both tested on every platform; no test depends on the host's path rules or starts a process.
- Process launch sits behind `IFdCommandLauncher`; units use `RecordingCommandLauncher`. The real launcher, per-job output buffering and the batch command-line length split need a child process and an integration test project, so they are filed as BL-046 (depends on BL-009).
- Measure-CodeQuality.ps1 -Library Snip.Fd.Exec.UnitLibrary: 100% line, 100% branch, worst CRAP 10, 0 failing members.
- The first run was cut off before finishing; the resumed run verified the tests (99 green), ran the quality gate, filled in BL-046 and finished the task.

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-16: Backlog -> Doing. Criteria at claim: 3db79b45 cac5adfd.
- 2026-12-16: Doing -> Done. fd's exec placeholders, templates, runner and exit rule ported behind a launcher seam; quality gate green
