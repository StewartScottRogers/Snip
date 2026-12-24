---
id: BL-482
title: Port --debug and --trace of snip search
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-066]
touches: [Original/Ripgrep/Snip.Ripgrep.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.UnitTests, Original/Ripgrep/Snip.Ripgrep.Options.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Options.UnitTests, Original/Ripgrep/Snip.Ripgrep.Searcher.UnitLibrary/Preprocessing, Original/Ripgrep/Snip.Ripgrep.Searcher.UnitTests/Preprocessing, Original/Ripgrep/Snip.Ripgrep.Printer.UnitLibrary/Colours/HyperlinkFormat.cs, Original/Ripgrep/Snip.Ripgrep.Printer.UnitTests/Colours/HyperlinkFormatTests.cs, Shared/Ignore/Snip.Ignore.UnitLibrary, Shared/Ignore/Snip.Ignore.UnitTests, Conformance/Ripgrep/Snip.Conformance.Ripgrep.IntegrationTests, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Hosts/Api/Snip.Api.UnitTests/SnipClientTests.cs, Hosts/Mcp/Snip.Mcp.UnitTests/SnipMcpHostTests.cs, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-482 — Port --debug and --trace of snip search

## Goal

`snip search --debug` and `--trace` print rg 16.0.0's messages to standard error, or the ones that make no sense in Snip are recorded as left out.

## Context

BL-066 refuses both with exit 2, although rg's own "No files were searched" message tells the user to run with --debug. The messages name Rust modules and source lines (`rg: DEBUG|ignore::walk|crates\ignore\src\walk.rs:1810: ignoring ...`); measure which are worth giving first.

## Acceptance criteria

- [x] `--debug` tells for each skipped file which rule skipped it, in the words measured on rg 16.0.0, in unit tests.
- [x] Both are gone from RipgrepUnportedOptions and from `snip --ai-help`'s refused list.
- [x] The changed libraries meet the quality gates (Measure-CodeQuality.ps1).

## Notes

- Decided in ADR-0322: the messages keep the Rust file and line of rg; those about the engines of rg itself, and the hostname, are left out.
- `touches` widened. Options: the log level, what became of the config file, the globs of a type in the order rg shows them, and `-E` checked where it is
  parsed. Searcher and Printer: the messages of `-z`, and the text of a hyperlink format. `Snip.Ignore`: nothing outside it can tell which line of which file
  decided, so `IgnoreDirectory.FindDecidingRule` was added. The rest is tests, the known differences and the ADR.
- Compared by hand with the pinned rg on Windows, exit code, stdout and stderr without the messages left out: 116 command lines the same, and three
  different for one cause that is older than this task: a link to nothing when standard output is a file on Windows (BL-785). On Linux 16 command lines, with
  control characters and quotes in names, a named pipe and links: the same, the lines sorted where rg does not sort them. A name that is
  not UTF-8 cannot be opened by .NET on Linux, and its byte is shown as U+FFFD (ADR-0322).
- `snip find`, `disk` and `list` print the same before and after on one tree of rg's source. Mean processor time of 30 runs of `find -e`: 442 ms before,
  448 ms after, on a busy computer; on an empty directory 391 and 387.
- The BL-480 line of KnownDifferences.txt was stale: `--no-ignore --ignore-vcs --files` and `--generate complete-nushell` are in the differential
  tests and match the pinned rg.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 970e3a89 4e5f45a5 db405df1.
- 2026-12-23: Doing -> Done. Both options print rg 16.0.0's messages but those ADR-0322 leaves out; -E is checked as it is parsed. All five changed libraries at 100% line and branch coverage. Ripgrep differential tests on Windows: 291 passed, 12 inconclusive or skipped; 45 of fd passed. Links to nothing with redirected output filed.
