---
id: BL-334
title: Create Snip.Csvkit.Csvpy: load the file as csvpy does and stop where the shell starts
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-286]
touches: [Original/Csvkit/Snip.Csvkit.Csvpy.UnitLibrary, Original/Csvkit/Snip.Csvkit.Csvpy.UnitTests, Snip.slnx]
requirement: none
created: 2026-12-18
completed: 2026-12-18
---
# BL-334 — Create Snip.Csvkit.Csvpy: load the file as csvpy does and stop where the shell starts

## Goal

Original/Csvkit/Snip.Csvkit.Csvpy.UnitLibrary ports csvpy up to the Python shell and then answers as ADR-0153 decides: after a successful load it writes `csvpy: Snip does not embed a Python interpreter, so there is no shell to start.` to standard error and exits 1.

## Context

Source: csvkit 2.2.0 csvpy.py and cli.py. Ported: --dict, --agate, --no-number-ellipsis, -y, -I, the `csvpy cannot accept input as piped data via STDIN.` argparser.error (exit 2), the file open error, reading the file as agate.csv.reader, DictReader (skip-lines applied) or agate.Table.from_csv (skip_lines, sniff_limit with -1 meaning None, column types). The welcome text csvkit builds is not printed. Add the projects with .claude/skills/new-project/SKILL.md, register them in Snip.slnx, and give each its own CLAUDE.md (at most 8,192 characters). Expose one entry point as CsvsortTool.Run does. Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per part), ADR-0153 (this design). csvkit, agate and agate-sql are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source or SQLite's documentation with a unit test citing the source line or page.

## Acceptance criteria

- [x] Unit tests pin every csvpy option in Documentation/Product/Upstreams/Csvkit.md, the removed options (-l, --zero, --add-bom) being rejected, and -V printing `csvpy 2.2.0`.
- [x] Unit tests pin the STDIN error (text, exit 2), a missing file's csvkit exception line (exit 1), and a malformed CSV failing during --agate loading exactly as csvsort's reader does.
- [x] Unit tests pin the final message and exit 1 for the default, --dict and --agate modes, and that nothing is written to standard output.
- [x] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

BCL survey: System.IO; the reader and table come from Snip.Csvkit.Agate. Snip runs no Python: no process is launched.

2026-12-18 (delivery): measured nothing (csvkit has no binary); pinned from csvpy.py, cli.py, agate csv_py3.py and CPython 3.14 csv.py, _csv.c and getargs.c. The default and --dict modes read only the -K lines, so a malformed file loads there and only fails under --agate; --dict with -H raises CPython's `TypeError: this function got an unexpected keyword argument 'header'`. 84 unit tests; Measure-CodeQuality: 100% line and branch, worst CRAP 6.

## Log

- 2026-12-18: Created (BL-158).
- 2026-12-18: Backlog -> Doing. Criteria at claim: 5be7f3b1 b8a47c42 80056218 f8e0fa2e.
- 2026-12-18: Doing -> Done. snip's csvpy library loads the file as csvkit does and ends with the no-shell message, exit 1
