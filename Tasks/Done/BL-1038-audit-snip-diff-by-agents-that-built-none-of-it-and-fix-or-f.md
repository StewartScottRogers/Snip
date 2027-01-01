---
id: BL-1038
title: Audit snip diff by agents that built none of it, and fix or file the findings
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-1037, BL-1040, BL-1041]
touches: [Original/Diff, Conformance/Diff]
lane: no
requirement: none
created: 2026-12-31
completed: 2026-12-31
---
# BL-1038 — Audit snip diff by agents that built none of it, and fix or file the findings

## Goal

`snip diff` is audited by agents that built none of it, and its findings are fixed or filed.

## Context

Stage 'audit' of CLAUDE.md, 'New commands go one at a time'. Interactive: the session starts fresh agents for security
(hostile files, patterns, formats and trees, in the console, API and MCP hosts), conformance against the pinned `diff`, and
truthfulness of its documents. They only report. This is not the audit office's run and writes nothing under `Audit/`.

## Acceptance criteria

- [x] Three fresh agents (security, conformance, truthfulness) have reported, and each finding is listed in Notes with what became of it.
- [x] Each finding that meets CLAUDE.md's rule for a task is fixed, with a test; the rest are one line in `KnownDifferences.txt`.
- [x] CI and Integration tests pass on the commit with the fixes.

## Notes

Three fresh agents reported on 2026-12-31 (commit 83308beb22). BL-1041 lists each finding by the number used here.

- Security: S1 (quadratic `--line-format` parse), S2 (`-d` run not cancellable) and S3 (operand open not cancellable)
  fixed, each with a test that failed first. S4 (regex limit is per match): wording corrected.
- Conformance: C1 (`-x` before `--ignore-file-name-case` silently left files out) and C5 (width of byte 0xAD) fixed with
  tests. C3, C4 (`-` with `--from-file` or `--to-file`): plain cases fixed, corner cases one line each in
  `KnownDifferences.txt`. C6 to C10 fixed. C2 (`-Z` in a UTF-8 locale): behaviour unchanged, recorded accurately in
  `KnownDifferences.txt` and `SCOPE.md`.
- Truthfulness: T1 to T10 corrected.
- Found by the fix, noted only in `KnownDifferences.txt`: on Windows an operand such as `*.txt` ends `Input/output error`.
- Found by CI on the fixes: `--help` had CRLF line ends in a build from a Windows checkout. Fixed in c33e5093b1, on which
  CI and Integration tests passed with no failed test in the logs.

## Log

- 2026-12-31: Created.
- 2026-12-31: Backlog -> Doing. Criteria at claim: 27680ccb 6c51bd9a 94fcf498.
- 2026-12-31: Doing -> Backlog. The three audits have reported; BL-1041 fixes the findings first.
- 2026-12-31: Backlog -> Doing. Criteria at claim: 27680ccb 6c51bd9a 94fcf498.
- 2026-12-31: Doing -> Done. snip diff is audited; the findings are fixed or recorded, and CI and Integration tests pass on c33e5093b1.
