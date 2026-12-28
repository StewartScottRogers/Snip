---
id: BL-996
title: Show the created time in snip list on Linux where eza does
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Eza, Conformance/Eza]
requirement: none
created: 2026-12-27
completed: 2026-12-27
---
# BL-996 — Show the created time in snip list on Linux where eza does

## Goal

snip list -U on Linux shows the birth time eza shows.

## Context

Snippy reported on 2026-12-28 (Snippy.Snip 0.1.0-preview.4, Linux container): `snip list -l -U <folder>` prints a dash in the created column. Not compared with eza. Measure the pinned eza on Linux first. eza is EUPL-1.2: never read its source. Any platform call uses the base class library only.

## Acceptance criteria

- [x] The Notes give what eza shows where the file system records a birth time and where it does not; snip matches it, with a test, or the Notes say why it already does.

## Notes

Measured with eza 0.23.5 (gnu) in Linux containers, never from its source:

- Where the file system records a birth time (overlayfs, tmpfs) eza shows it under `-U`, a link its own and, with `-X`, its
  target's; `--sort=created` sorts by it, and entries without one come first.
- Where it records none (`/proc`, a mounted Windows folder) or `statx` is refused (seccomp, ENOSYS or EPERM) eza shows `-`.
- snip showed `-` everywhere, because the runtime gives no birth time on Linux. It now asks `statx` (ADR-0552) and matches in
  all the cases above, but for the last two nanosecond digits (a line in `KnownDifferences.txt`).
- Found on the way and fixed: a file time past the year 9999, which tmpfs stores, ended `snip list` in a crash; it now shows
  `-` (a second line in `KnownDifferences.txt`).
- `Documentation/` (ADR-0552 and its index row) and `KnownDifferences.txt` are outside `touches`: the ADR folder and the list.

## Log

- 2026-12-27: Created.
- 2026-12-27: Backlog -> Doing. Criteria at claim: e2e77c69.
- 2026-12-27: Doing -> Done. snip list -U shows the birth time on Linux where eza does, and - where eza does.
