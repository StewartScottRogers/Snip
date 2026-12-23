---
id: BL-398
title: Split FZF_DEFAULT_OPTS as fzf's go-shellwords parser does
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-357]
touches: [Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfShellWords.cs]
requirement: none
created: 2026-12-18
completed:
---
# BL-398 — Split FZF_DEFAULT_OPTS as fzf's go-shellwords parser does

## Goal

`FZF_DEFAULT_OPTS` (and any other option string fzf splits) is split into words exactly as fzf 0.76.0's go-shellwords parser splits it.

## Context

BL-357 found that `FzfShellWords` treats `;&|<>`, tab, newline and `(` differently from go-shellwords, which fzf uses, and wrote `FzfShellWordsParser` in Snip.Fzf.Process for `--with-shell`. `FZF_DEFAULT_OPTS` still goes through `FzfShellWords` and was not measured. Measure fzf 0.76.0 with those characters in `FZF_DEFAULT_OPTS` (`--filter` mode, Windows and Linux under WSL), then fix the splitter. If the two splitters should be one, the shared one belongs where both libraries may reference it (ADR-0004); record the choice.

## Acceptance criteria

- [ ] Tests pin fzf 0.76.0's measured splitting of `FZF_DEFAULT_OPTS` for `;`, `&`, `|`, `<`, `>`, tab, newline, `(`, quotes and backslashes, each row citing the measurement.
- [ ] `snip fuzzy` splits `FZF_DEFAULT_OPTS` as those tests pin, and Snip.Fzf.Options stays at 100% line and branch coverage.

## Notes

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 00e9b091 a61ceb26.
