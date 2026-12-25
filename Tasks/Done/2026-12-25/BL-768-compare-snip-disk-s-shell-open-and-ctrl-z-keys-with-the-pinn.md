---
id: BL-768
title: Compare snip disk's shell, open and Ctrl+Z keys with the pinned gdu by an automated pseudo-terminal test
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-533]
touches: [Conformance/Gdu, Conformance/Harness/Snip.Conformance.PseudoTerminal.IntegrationTests, Documentation/Planning/Decisions/ADR-0312-snip-disk-starts-a-shell-and-opens-items-as-gdu-does-but-never-by-a-path-that-depends-on-the-listed-directory.md]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-768 — Compare snip disk's shell, open and Ctrl+Z keys with the pinned gdu by an automated pseudo-terminal test

## Goal

A differential test runs b, o and Ctrl+Z in the pinned gdu and in snip disk in a pseudo-terminal, and fails when they part.

## Context

BL-541 ported these keys (ADR-0312) and compared them by hand in a Linux container; only unit tests with fakes guard them now. The starts themselves (SystemChildProcesses, UnixDetachedProcess, WorkingDirectory, PosixJobControl) are excluded from coverage. BL-533 makes the pseudo-terminal comparison. Give both programs stand-ins that write down their arguments, directory and streams: --shell for b, an xdg-open first in PATH for o. Never let either open a window or a real handler.

## Acceptance criteria

- [x] On Linux, tests compare the arguments, directory and streams of the programs b and o start for names with a space, quotes, shell characters, a line feed, a leading dash and a byte that is not UTF-8.
- [x] On Linux, a test stops both with Ctrl+Z, continues them, and finds the terminal's modes as before each time.
- [x] On Windows, a test runs b in both with a stand-in shell.
- [x] The differences ADR-0312 keeps are not reported as failures.

## Notes

- `touches` widened: the pseudo-terminal driver needed standard output on the terminal, waits for a file and for repeated output, and to kill
  stopped jobs in groups of their own; ADR-0312 names the tests.
- Linux stand-ins are shell scripts that record `/proc/self` facts byte for byte; `PATH` holds only them and `stty`, so no real opener can be found.
  On Windows the shell is the test project's own executable (`StandInShell`), also given as `COMSPEC`.
- The differences ADR-0312 keeps have tests that say what each program does. No new difference was found.

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 3c53fb43 e8e354e8 d9e80f0d 84990fa1.
- 2026-12-24: Doing -> Done. Tests compare what b and o start, and Ctrl+Z, in snip disk and the pinned gdu 6.0.0 on Linux, and b on Windows, always with stand-ins.
