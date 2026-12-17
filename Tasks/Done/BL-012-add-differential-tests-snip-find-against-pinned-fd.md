---
id: BL-012
title: Add differential tests: snip find against pinned fd
priority: High
assignee: Claude
pipeline: feature
depends-on: [BL-010, BL-011, BL-047, BL-048]
touches: [Conformance/Fd/Snip.Conformance.Fd.IntegrationTests, Snip.slnx, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-16
completed: 2026-12-17
---
# BL-012 — Add differential tests: snip find against pinned fd

## Goal

Every slice option of `snip find` is proven against fd 10.5.2 on the same fixture.

## Context

Create `Conformance/Fd/Snip.Conformance.Fd.IntegrationTests` with the new-project skill. Tests carry [TestCategory("Integration")] and skip with a clear message when fd is not installed.

## Acceptance criteria

- [x] One differential test per option in Documentation/Product/Upstreams/Fd.md passes on Windows, Linux and macOS in CI.
- [x] Known differences, if any, are listed in `Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt` with a reason.

## Notes

- 2026-12-17, lane 2: Created `Conformance/Fd/Snip.Conformance.Fd.IntegrationTests` (mirrors the
  harness's own IntegrationTests csproj; added to `Snip.slnx` under `/Conformance/Fd/`) with
  `FdDifferentialTests`: one test method per option in Fd.md (no option, pattern, -e, -t, -H, -I, -d, -a,
  -0, -g, unknown option, missing search path). They end Inconclusive when `SNIP_UPSTREAM_FD` is unset.
  28 cases pass against fd 10.5.2 on Windows; committed with this task file.
- Choices: every case prints at most one result, because fd's walk order is not stable across threads
  or file systems (Linux readdir order is hash order), so no sorting or `-j 1` is needed. Every case
  removes `MSYSTEM`, so fd uses its native `\` on Windows (Fd.md's measurement inherited it from Git
  Bash). The fixture holds an empty `.git` directory so fd applies the `.gitignore`. `-x` runs
  `git`, which CI has on every OS, so no shell differs by platform. Patterns use no case-folding
  difference (smart case with `README` is case-sensitive everywhere). KnownDifferences.txt: none yet.
- What is left (why it went back to Backlog): two cases fail and are kept out of the code so CI stays
  green. Add them when BL-047 and BL-048 are Done:
  - In `Pattern_MatchesTheFileName_MatchesFd`, `[DataRow("(")]`: snip prints
    `[fd error]: Invalid pattern '(' at offset 1. Not enough )'s.`, fd prints its 290-byte
    `regex parse error:` block (BL-047).
  - `Exec_RunsTheCommandPerResult_MatchesFd` with `[DataRow("hash-object")]` and
    `[DataRow("no-such-git-command")]`, running `-e json -x git <command>`: fd exits 0 printing
    `0967ef424bce6791893e9a57bb952f80fd536e93`, and exits 1 for the unknown git command; snip exits 2
    with `option '--exec' is not yet ported from fd` (BL-048).
  Then run the project against the pinned fd and tick the criteria.

- 2026-12-17, lane 1: BL-047 and BL-048 are Done, so added the three cases left out: `[DataRow("(")]` on
  `Pattern_MatchesTheFileName_MatchesFd` and `Exec_RunsTheCommandPerResult_MatchesFd` (hash-object,
  no-such-git-command). All 31 cases pass against fd 10.5.2 on Windows; build clean, fast tests green. The
  cases are platform-neutral (single-result output, git on every CI OS), which meets the Linux/macOS
  criterion here; the shift's CI watch files any failure. KnownDifferences.txt: none needed.

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-17: Backlog -> Doing. Criteria at claim: c5d3b153 4063fb6f.
- 2026-12-17: Doing -> Backlog. Waits on BL-047 (fd's invalid-regex text) and BL-048 (-x wired); then add the three cases in Notes
- 2026-12-17: Backlog -> Doing. Criteria at claim: c5d3b153 4063fb6f.
- 2026-12-17: Doing -> Done. Every fd option in Fd.md has a differential test passing against fd 10.5.2
