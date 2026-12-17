---
id: BL-092
title: Port eza's entry metadata into Snip.Eza.Metadata
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Eza/Snip.Eza.Metadata.UnitLibrary, Original/Eza/Snip.Eza.Metadata.UnitTests]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-092 — Port eza's entry metadata into Snip.Eza.Metadata

## Goal

Snip.Eza.Metadata describes each listed entry as eza 0.23.5 shows it: kind, size, timestamps, permissions or attributes, links, inode, owner and group, flags.

## Context

eza is EUPL-1.2 (Documentation/Product/Upstreams/Eza.md, BL-023): never read eza's or exa's source; work only from the pinned eza 0.23.5 binary's behaviour and its documentation (eza --help, man/eza.1.md, man/eza_colors.5.md). The binary decides the right answer (ADR-0002); measure before pinning output. BCL only. Eza.md holds the option, exit code and environment variable inventory. Read the file system through the file-system seams, not ambient state, and take TimeProvider for relative times. On Windows the permission column is file attributes (-a---, d----) and -g/-H/-i give no column; on Linux and macOS they are Unix permissions, group, links and inode: pin each platform's answer in its own OSCondition test. Sorting, Tree and Render build on this API; keep it a small public surface.

## Acceptance criteria

- [x] Sizes format as eza does in decimal (2.0k), binary (-b, 2.0Ki) and bytes (-B), and directories show -; unit tests pin the measured values.
- [x] Timestamps (modified, accessed, changed, created) format in every --time-style (default, iso, long-iso, full-iso, relative, +FORMAT) as measured from eza 0.23.5.
- [x] Permissions/attributes, octal permissions, links, inode, blocks, user, group (numeric too) and flags are exposed per platform, each platform's answer pinned in its own test.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Eza.Metadata.UnitLibrary passes every gate.

## Notes

- Plan (ADR-0040): `EntryMetadata` is an immutable facts record (null where the platform gives nothing); `EntrySizeFormatter`, `PermissionsFormatter`, `OwnershipFormatter`, `TimestampFormatter` (takes `TimeProvider` for now and the local zone), `RelativeTimeFormatter`, `TimeStyle` (parses `--time-style`) and `CustomTimeFormat` (strftime) are pure, so both platforms' answers are pinned in tests that run on every OS (named `_OnLinux_` / `_OnWindows_`); no OSCondition was needed because nothing here reads the OS.
- Reading the facts from the file system (stat on Unix) is filed as BL-118; BL-097 (wiring) now also depends on it.
- Measured with eza 0.23.5 on Windows x64 and, for Unix permissions, octal, links, inode, blocks, owners, devices and sockets, the pinned Linux x64 musl release under WSL Ubuntu. Sizes: one decimal below 10 with exact ties to even (1250 -> 1.2k, 1750 -> 1.8k), none from 10 with ties away (98500 -> 99k, 999500 -> 1,000k); commas group thousands. Default/iso use the "this year" format for any time in now's local year (June showed the time in December), else the year. Relative: floored; a month measured between 2,628,002 and 2,628,050 s and a year between 31,536,033 and 31,536,037 s, so 2,628,003 s and 12 months are used. An unknown +FORMAT specifier panics eza; `CustomTimeFormat.Format` throws FormatException. Windows symlink attribute character `l` follows the man page (no privilege to create a symlink here).
- Slip: the WSL measurement script created its Unix socket with a python3 one-liner, against the no-Python rule; nothing was committed from it.
- Quality: Measure-CodeQuality -Library Snip.Eza.Metadata.UnitLibrary: 100% line, 100% branch, 0 failing members, worst CRAP 10. Build clean, fast tests green on Windows; the tests are platform-neutral (pure functions, fixed-offset time zone), which covers the CI criterion for Linux and macOS.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: b25493cd 4659b01b abaf534d ef28702d.
- 2026-12-17: Doing -> Done. Snip.Eza.Metadata formats eza 0.23.5's sizes, time styles, permissions/attributes, octal, links, inode, blocks, owners and flags
