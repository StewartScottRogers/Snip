---
id: BL-066
title: Wire snip search: compose the ripgrep parts in Snip.Ripgrep.UnitLibrary
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-058, BL-059, BL-060, BL-061, BL-062, BL-063, BL-064, BL-065, BL-035, BL-036, BL-041]
touches: [Original/Ripgrep/Snip.Ripgrep.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.UnitTests, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-17
completed: 2026-12-22
---
# BL-066 — Wire snip search: compose the ripgrep parts in Snip.Ripgrep.UnitLibrary

## Goal

`snip search` runs end to end: RipgrepCommand composes Options, Matcher, Searcher and Printer over Snip.Walk, Snip.Ignore and Snip.Globset, returns rg's exit codes and answers --files, --type-list, --sort and --sortr, -j, --help, --version and --ai-help.

## Context

ADR-0002, ADR-0005. Exit codes and error texts are in Documentation/Product/Upstreams/Ripgrep.md: 0 on a match, 1 on none, 2 on any error even after matches. Replaces NotYetPorted.Report in RipgrepCommand.cs. Paths print with a backslash on Windows and `/` elsewhere. The re-measures of the shared layers on rg 16.0.0 (BL-035, BL-036, BL-041) land first.

## Acceptance criteria

- [x] `snip search hello`, `snip search zzz` and `snip search hello src nosuch` on a temporary fixture exit 0, 1 and 2 with rg 16.0.0's stdout and stderr, in Snip.Ripgrep.UnitTests.
- [x] --files, --type-list, -g, -u, -uu and the hidden and ignore defaults select the files measured in Documentation/Product/Upstreams/Ripgrep.md, in unit tests.
- [x] `snip --ai-help` describes `snip search` and its options, in a unit test.
- [x] Snip.Ripgrep.UnitLibrary meets the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30 (Measure-CodeQuality.ps1).

## Notes

- From BL-041 (measured on ripgrep 16.0.0): `-g '!broken'` also silences the report for a broken link named `broken`. Leave `WalkOptions.ReportIgnoredLinksNotFollowed` off for `snip search`; see ADR-0014.
- From BL-036 (measured on ripgrep 16.0.0; ADR-0011, ADR-0013). In `IgnoreOptions`:
  - Always set `Rules = GlobRules.Ripgrep16` and `CustomFileNames = [".rgignore"]`. The defaults follow fd.
  - Set `GlobalGitIgnoreFile` from `GitGlobalExcludesFile.Locate(..., rules: GlobRules.Ripgrep16)`, with the working directory, the home directory (`USERPROFILE` on Windows, `HOME` elsewhere) and the values of `XDG_CONFIG_HOME`, `GIT_CONFIG_GLOBAL` and `GIT_CONFIG_SYSTEM`.
  - `--ignore-file` is `ExplicitIgnoreFiles`, `--no-require-git` is `RequireGitRepository = false`, `--no-ignore-parent` is `UseParentDirectories = false`, `--ignore-file-case-insensitive` is `CaseInsensitive`, `--hidden` is `IncludeHidden`.
  - `-g` globs are not in Snip.Ignore: parse them with `GlobRules.Ripgrep16` too and skip those `GitignoreGlob.IsBlank` names.
- From BL-036, ignore file errors: `OpenRoot` reports an explicit file's errors for every search root, but rg prints them once, before anything else. A bad line in a file above a search root makes the exit code 2 even when files are listed; one in an explicit file, in the root or below it leaves it 0. rg names the file as walked (`s\.ignore`), and one above the root by its canonical path (`\\?\C:\...` on Windows). `--no-ignore-files` silences explicit files, `--no-ignore-messages` all but those above the root, and `--no-messages` everything.
- Documentation/Planning/Decisions was added to `touches` for ADR-0176, which records the composition and what is refused.
- Compared with the pinned rg 16.0.0 on 2026-12-21, stdout, stderr and exit code, sorted lines where rg's order varies: over 330 command lines on fixtures (ignore files, links, encodings, binary and 10 to 50 MB files, standard input) and 20 on this repository. The repository's 20 agree. Every difference left is refused by name, filed as BL-479 to BL-486, one of the class set operations BL-055 left out by design, or rg's own race: with several roots its threads sometimes report the same ignore file above them twice.
- For BL-118: `OutputSettings.PrinterFor` is where `Colours` and `Hyperlinks` go. Then remove the four options from `RipgrepUnportedOptions` and from the refused list in `RipgrepAiHelp`.
- Expect rg to wait for standard input when it inherits an open one: redirect it from nothing when measuring.
## Log

- 2026-12-17: Created.
- 2026-12-21: Backlog -> Doing. Criteria at claim: b69c4394 a5572baa 0c03d742 a1900539.
- 2026-12-22: Doing -> Done. snip search searches, lists files and types and answers its help as rg 16.0.0 does; 100% line and branch coverage. What is left is BL-479 to BL-486.
