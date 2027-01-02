---
id: BL-1059
title: snip archive: list tar and gzipped tar from a file or standard input, in all three hosts
priority: High
assignee: Claude
pipeline: direct
depends-on: [BL-1058]
touches: [Original/Archive, CommandLine/Composition, Snip.slnx]
requirement: none
created: 2027-01-02
completed:
---
# BL-1059 — snip archive: list tar and gzipped tar from a file or standard input, in all three hosts

## Goal

`snip archive -t` and `-tv` list a tar or gzipped tar as bsdtar does.

## Context

Scope: Snippy ADR-0014 (Documentation/Planning/Decisions/ADR-0014-add-snip-archive.md on Snippy's master), stage 2 of ADR-0012. Stewart, 2027-01-02: "sign off snip diff and start archive". No release.

## Acceptance criteria

- [ ] `-t`, `-v`, `-f`, `--numeric-owner`, `-z`, standard input, `--help` and `--version` work through Console, Api and Mcp.
- [ ] What writes or is unread (`-c`, `-r`, `-u`, `-x` without `-O`, other formats) is refused with a message that says so.
- [ ] Members are streamed: memory does not grow with their size; hostile headers are bounded.

## Notes

## Log

- 2027-01-02: Created.
- 2027-01-02: Priority High: the Cookbook Author put it before the audit's tasks.
