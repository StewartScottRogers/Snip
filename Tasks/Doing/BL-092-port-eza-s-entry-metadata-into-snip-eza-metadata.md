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
completed:
---
# BL-092 — Port eza's entry metadata into Snip.Eza.Metadata

## Goal

Snip.Eza.Metadata describes each listed entry as eza 0.23.5 shows it: kind, size, timestamps, permissions or attributes, links, inode, owner and group, flags.

## Context

eza is EUPL-1.2 (Documentation/Product/Upstreams/Eza.md, BL-023): never read eza's or exa's source; work only from the pinned eza 0.23.5 binary's behaviour and its documentation (eza --help, man/eza.1.md, man/eza_colors.5.md). The binary decides the right answer (ADR-0002); measure before pinning output. BCL only. Eza.md holds the option, exit code and environment variable inventory. Read the file system through the file-system seams, not ambient state, and take TimeProvider for relative times. On Windows the permission column is file attributes (-a---, d----) and -g/-H/-i give no column; on Linux and macOS they are Unix permissions, group, links and inode: pin each platform's answer in its own OSCondition test. Sorting, Tree and Render build on this API; keep it a small public surface.

## Acceptance criteria

- [ ] Sizes format as eza does in decimal (2.0k), binary (-b, 2.0Ki) and bytes (-B), and directories show -; unit tests pin the measured values.
- [ ] Timestamps (modified, accessed, changed, created) format in every --time-style (default, iso, long-iso, full-iso, relative, +FORMAT) as measured from eza 0.23.5.
- [ ] Permissions/attributes, octal permissions, links, inode, blocks, user, group (numeric too) and flags are exposed per platform, each platform's answer pinned in its own test.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Eza.Metadata.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: b25493cd 4659b01b abaf534d ef28702d.
