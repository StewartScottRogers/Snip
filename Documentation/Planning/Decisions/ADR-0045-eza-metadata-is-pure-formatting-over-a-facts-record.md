# ADR-0045: eza's entry metadata is pure formatting over a facts record

- Status: Accepted
- Date: 2026-12-17
- Decided by Claude under Stewart's delegation (BL-092)

## Context

`Snip.Eza.Metadata` must describe each entry as eza 0.23.5 shows it: size, timestamps in every
`--time-style`, permissions or Windows attributes, octal permissions, links, inode, blocks, owners
and flags. Sorting, Tree and Render build on it, so its public surface must stay small. The
values differ by platform (attributes on Windows, Unix permissions elsewhere), and reading links,
inode, blocks and owners on Linux and macOS needs `stat`, which the base class library does not
expose.

## Decision

- `EntryMetadata` is an immutable record of the facts; a fact the platform does not give is null.
  The formatters (`EntrySizeFormatter`, `PermissionsFormatter`, `OwnershipFormatter`,
  `TimestampFormatter`, `RelativeTimeFormatter`, `CustomTimeFormat`) are pure functions of it, so
  both platforms' answers are pinned in unit tests that run on every OS.
- Reading the facts from the file system is its own follow-up task, behind a seam, so the
  platform-specific reading does not hold this library's coverage hostage.
- Every value is measured from the pinned binary (Windows x64, and Linux x64 under WSL):
  sizes below the base are whole bytes; above, one decimal below 10 with exact ties (x.25, x.75)
  to even, and none from 10 with ties away from zero; thousands take commas (on Windows only: ADR-0520). A file in now's
  local year shows the "this year" format, anything else the "other years" one.
- `relative` floors the elapsed time to its largest unit; measured bounds put a month between
  2,628,002 and 2,628,050 seconds and a year between 31,536,033 and 31,536,037 seconds, both
  consistent with a month of 2,628,003 seconds and a year of twelve months, which Snip uses.
  Times not in the past show `now`.
- An unknown `+FORMAT` specifier makes eza panic while rendering; `CustomTimeFormat.Format` throws
  `FormatException`, and the wiring decides the exit.
- Month and day names are always English, as measured; thousands separators are commas, on Windows only (ADR-0520).

## Consequences

The library has no file-system or OS dependency and holds 100% coverage on any platform. Render
pads columns; Options parses `--time-style` through `TimeStyle.TryParse`.
