---
id: BL-041
title: Re-measure Snip.Walk on the pinned ripgrep 16.0.0 and fd 10.5.2
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-039, BL-019]
touches: [Shared/Walk/Snip.Walk.UnitLibrary/WalkSteps.cs, Shared/Walk/Snip.Walk.UnitLibrary/WalkOptions.cs, Shared/Walk/Snip.Walk.UnitLibrary/CLAUDE.md, Shared/Walk/Snip.Walk.UnitTests/DirectoryWalkerTests.cs, Documentation/Planning/Decisions/ADR-0014-walk-trees-in-steps-over-a-seam.md]
lane: no
requirement: none
created: 2026-12-16
completed: 2026-12-21
---
# BL-041 — Re-measure Snip.Walk on the pinned ripgrep 16.0.0 and fd 10.5.2

## Goal

Snip.Walk's behaviour is confirmed against the pinned ripgrep 16.0.0 and fd 10.5.2, and corrected where it differs.

## Context

ADR-0014 lists what BL-004 measured, on ripgrep 15.1.0 for Windows only, and what it chose without measuring. The
cases to repeat are those of `DirectoryWalkerTests`: build each tree in a temporary directory and list it with
`rg --files`, with and without `--sort path`, and with `fd`.

## Acceptance criteria

- [x] The versions measured, 16.0.0 and 10.5.2, are recorded under Notes.
- [x] Links followed and not, loops, broken links, a broken link as a root, unlistable directories at and above the depth limit, and minimum depth were run on both binaries, and each difference from the tests is listed under Notes.
- [x] Each difference is fixed in Snip.Walk with a unit test, and its `CLAUDE.md` no longer calls the behaviour provisional.
- [x] Measure-CodeQuality.ps1 passes for Snip.Walk.UnitLibrary.

## Notes

- Interactive only: the pinned binaries must be installed first. Remove `lane: no` once `Set-DifferentialEnvironment.ps1` reports ripgrep 16.0.0 and fd 10.5.2 as found.
- `touches` gained `WalkOptions.cs` (the new option below) and ADR-0014 (it stated the 15.1.0 behaviour). No task in Doing touches either.
- Measured 2026-12-21 on Windows 11: `rg --version` says ripgrep 16.0.0 (rev 669cb4c755), `fd --version` says fd 10.5.2.
  Each tree was listed with `rg --files`, `rg --files --sort path`, `fd --show-errors` and `fd --show-errors -j1`.
- Differences from the tests, both fixed in Snip.Walk with unit tests:
  1. An unlistable directory at the depth limit: the parallel walk reported it (as rg 15.1.0 did). Neither rg 16.0.0 walk
     reports it, nor does fd. With `--one-file-system` both report it at the limit too, as Snip.Walk already did.
  2. A link that cannot be followed and is ignored or hidden: the walk always reported it. rg 16.0.0 does not report it,
     fd 10.5.2 still does. New `WalkOptions.ReportIgnoredLinksNotFollowed`, off by default, chooses. A pattern for
     directories only (`broken/`) does not match such a link.
- No difference: links not followed; links followed; a loop, reported even when ignored; a broken link as a root (rg reports
  it with and without `-L`; fd refuses it as "not a directory" before walking, which is its port's message); two links to each
  other; an unlistable directory above the limit and as a root; `--max-depth` 0, 1 and 2; fd's `--min-depth` 0, 2 and 3, which
  does not hide loops or unlistable directories above it (rg has no minimum depth); another file system through a followed link.
- For the ports: with `-L`, fd prints a link whose target is missing as a result, not an error, even an ignored one, and
  `--min-depth` hides it; two links to each other are errors. rg's `-g '!broken'` silences the report as an ignore rule does,
  which matters to BL-066.
- Measured on Windows only. Snip.Walk was then run on a real tree with the same links and a directory denied to the user, and
  its paths and problems matched the binaries.

## Log

- 2026-12-16: Created while finishing BL-004.
- 2026-12-21: Backlog -> Doing. Criteria at claim: 2584f71f b003bfb5 dac90305 cbc1de9f.
- 2026-12-21: Doing -> Done. Snip.Walk matches the pinned ripgrep 16.0.0 and fd 10.5.2: an unlistable directory at the depth limit is not reported, and ports choose whether ignored broken links are reported
