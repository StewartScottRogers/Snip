---
id: BL-849
title: Decide whether the preview's Windows and Linux files wait for macOS
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-846]
touches: [.github/workflows/release.yml, .github/release/Test-ReleaseFiles.ps1, DOWNLOAD.md]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-849 — Decide whether the preview's Windows and Linux files wait for macOS

## Goal

It is decided whether `preview` gets its Windows and Linux files before the macOS jobs end, and `release.yml` does what was decided.

## Context

Since BL-846 (ADR-0362) a preview build that has started finishes, and the next one waits for it. A build ends only when its six macOS jobs end, so a shortage of macOS runners delays the Windows and Linux files too, and the next build. ADR-0273, which Stewart decided, publishes a preview without a macOS file only once that job has ended.

The choices:

1. Leave it. One release holds one commit's files for every platform whose job succeeded. It can be hours behind `master`.
2. Publish Windows and Linux first and add the macOS files of the same commit when they are built. Windows and Linux users get new builds soon, but macOS links answer 404 until then, and `SHA256SUMS` and `resources.json` must be remade when files are added.
3. As 2, but keep the older macOS files until the new ones exist. Nothing answers 404, but one release then holds files of two commits, which ADR-0273 rejected.

Claude's suggestion: 1, unless `preview` still falls hours behind after BL-846 is on `master`.

## Acceptance criteria

- [x] An ADR records Stewart's choice and why.
- [x] If the choice is 2 or 3, `release.yml`, `Test-ReleaseFiles.ps1` and `DOWNLOAD.md` do and say it, and `preview` still never moves back.

## Notes

- 2026-12-24: Stewart chose 1, for now. Assigned to Claude only to record that. It is in ADR-0362's consequences; the second criterion asks for nothing under choice 1. A new task can ask again if `preview` keeps falling hours behind.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 20ca3e7e 00eadb34.
- 2026-12-24: Doing -> Done. Stewart decided to leave the preview as it is for now
