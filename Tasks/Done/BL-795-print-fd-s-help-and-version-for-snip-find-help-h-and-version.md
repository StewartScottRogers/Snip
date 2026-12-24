---
id: BL-795
title: Print fd's help and version for snip find --help, -h and --version
priority: High
assignee: Claude
pipeline: port
depends-on: [BL-584]
touches: [Original/Fd/Snip.Fd.Options.UnitLibrary, Original/Fd/Snip.Fd.Options.UnitTests, Original/Fd/Snip.Fd.UnitLibrary, Original/Fd/Snip.Fd.UnitTests, Conformance/Fd, Documentation/Product/Upstreams/Fd.md]
requirement: none
created: 2026-12-23
completed: 2026-12-23
---
# BL-795 — Print fd's help and version for snip find --help, -h and --version

## Goal

`snip find --help`, `-h` and `--version` print what the pinned fd 10.5.2 prints, on standard output, and exit 0.

## Context

Reported by Snippy, the book, on 2026-12-24: `find` is the first command it teaches and `--help` the first thing a reader tries. Clap's errors end in "For more information, try '--help'.", which leads to a refusal.

Measured on 2026-12-23 at cd1dc0a6: all three answer `snip find: option '--help' is not yet ported from fd.` (or the option given) with exit 2. The pinned fd exits 0 and prints 386 lines for `--help` and 38 for `-h` on Windows; its usage line there names `fd.exe`.

Start at `FdOptionCatalogue.cs` in Snip.Fd.Options, which lists `help` and `version` as not ported. ADR-0002 asks for the upstream's own bytes, and ADR-0016 and ADR-0026 already keep fd's name in its errors. fd's licence allows its text, unlike eza's (BL-682). Not yet measured: the text on Linux and macOS, wrapping by terminal width, colour at a terminal, and which option wins when help stands beside an invalid one.

## Acceptance criteria

- [x] Differential tests in Conformance/Fd compare `--help`, `-h`, `--version` and `-V` with the pinned fd: exit code, stdout and stderr, byte for byte.
- [x] Unit tests pin help beside another option, beside an invalid option before and after it, and after `--`, as measured on fd.
- [x] Any difference kept on purpose is recorded in an ADR with its reason.
- [x] Measure-CodeQuality.ps1 passes every gate for the changed libraries.

## Notes

- 2026-12-23: `touches` widened with Documentation/Product/Upstreams/Fd.md, which holds what was measured of fd. No task in Doing names it.
- 2026-12-23: measured on Windows x64 and Linux x64. macOS was not measured. Decisions and rules: ADR-0338. Coloured errors: BL-805.
- 2026-12-23: every fd differential test was run on Linux x64 in a container with the pinned fd from Get-UpstreamBinaries.ps1, because CI's Integration workflow has no fd: 105 passed, 0 failed, 11 skipped (the Windows pseudo-console cases). That includes BL-584's dash-path and empty-path cases. Without fd all 116 skip, so the comparisons ran.
- The coordinating session sends Snippy a second reply when this is done, and a `release` message when a release has it.
## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: b4f1c1e9 a1f776c3 079d823e 8b9977a0.
- 2026-12-23: Doing -> Done. snip find -h, --help, -V and --version print what fd 10.5.2 prints, wrapped and coloured as fd does.
