---
id: BL-398
title: Split FZF_DEFAULT_OPTS as fzf's go-shellwords parser does
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-357]
touches: [Original/Fzf/Snip.Fzf.Options.UnitLibrary, Original/Fzf/Snip.Fzf.Options.UnitTests, Original/Fzf/Snip.Fzf.Process.UnitLibrary, Original/Fzf/Snip.Fzf.Process.UnitTests/Running/FzfShellWordsParserTests.cs, Conformance/Fzf/Snip.Conformance.Fzf.IntegrationTests/FzfDifferentialTests.cs, Documentation/Product/Upstreams/Fzf.md, Documentation/Planning/Decisions/ADR-0206-fzf-text-is-split-into-words-by-one-parser-in-snip-fzf-options.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-18
completed: 2026-12-22
---
# BL-398 — Split FZF_DEFAULT_OPTS as fzf's go-shellwords parser does

## Goal

`FZF_DEFAULT_OPTS` (and any other option string fzf splits) is split into words exactly as fzf 0.76.0's go-shellwords parser splits it.

## Context

BL-357 found that `FzfShellWords` treats `;&|<>`, tab, newline and `(` differently from go-shellwords, which fzf uses, and wrote `FzfShellWordsParser` in Snip.Fzf.Process for `--with-shell`. `FZF_DEFAULT_OPTS` still goes through `FzfShellWords` and was not measured. Measure fzf 0.76.0 with those characters in `FZF_DEFAULT_OPTS` (`--filter` mode, Windows and Linux under WSL), then fix the splitter. If the two splitters should be one, the shared one belongs where both libraries may reference it (ADR-0004); record the choice.

## Acceptance criteria

- [x] Tests pin fzf 0.76.0's measured splitting of `FZF_DEFAULT_OPTS` for `;`, `&`, `|`, `<`, `>`, tab, newline, `(`, quotes and backslashes, each row citing the measurement.
- [x] `snip fuzzy` splits `FZF_DEFAULT_OPTS` as those tests pin, and Snip.Fzf.Options stays at 100% line and branch coverage.

## Notes

- Measured fzf 0.76.0 (96b2a980) on Windows 11 and on Linux (WSL 2, docker-desktop) with 60 option strings and two option files: identical answers. fzf also skips `#` comments in the variable and anywhere in the file, which this task did not name but the same parser does.
- `touches` widened: the two splitters became one, `FzfShellWordsParser` in Snip.Fzf.Options, which Snip.Fzf.Process now references (ADR-0206). No other task in Doing names these files.

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 00e9b091 a61ceb26.
- 2026-12-22: Doing -> Done. snip fuzzy splits FZF_DEFAULT_OPTS and the FZF_DEFAULT_OPTS_FILE file as fzf 0.76.0 does, comments included
