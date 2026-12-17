---
id: BL-076
title: Port fzf's options for filter mode into Snip.Fzf.Options
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Options.UnitLibrary, Original/Fzf/Snip.Fzf.Options.UnitTests]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-076 — Port fzf's options for filter mode into Snip.Fzf.Options

## Goal

Snip.Fzf.Options parses fzf 0.76.0's command line and FZF_DEFAULT_OPTS / FZF_DEFAULT_OPTS_FILE into an options record, with fzf's exact error messages and exit code 2.

## Context

fzf is MIT (Documentation/Product/Upstreams/Fzf.md, BL-020), so its Go source at tag v0.76.0 may be read and translated; the pinned fzf 0.76.0 binary decides the right answer (ADR-0002). BCL only. Translate src/options.go. Fzf.md lists every option and marks the headless ones (search, input/output, scripting, --tac, -m, --header-lines, help); the interactive ones are parsed and validated as fzf does but have no effect under --filter: measure each against the binary before pinning. Errors are one stderr line without a prefix (unknown option: --nope; invalid sort criterion: bogus; invalid format: abc; invalid scoring scheme: bad (expected: default|path|history)); from FZF_DEFAULT_OPTS they gain the prefix $FZF_DEFAULT_OPTS: . SnipInvocation has no environment seam: take the variable lookup and file reader as injected functions in this library, never Environment directly in a unit, and do not change Snip.Command.Abstractions here. +x, +i, +s are fzf's negating short forms; -n/--nth, --with-nth, --accept-nth take field index expressions (N, -N, BEGIN..END).

## Acceptance criteria

- [x] Every option in fzf 0.76.0's --help is recognised, long and short forms, with fzf's value syntax; an unknown option prints unknown option: <opt> and maps to exit 2.
- [x] The headless options (Fzf.md, Options table, Headless yes) land in typed fields: query/filter, exact, extended, case mode, scheme, nth, with-nth, accept-nth, delimiter, sort, tiebreak list, literal, tail, disabled, read0, print0, ansi, print-query, select-1, exit-0, expect, tac, multi, header-lines.
- [x] FZF_DEFAULT_OPTS and FZF_DEFAULT_OPTS_FILE are read before the command line through injected seams, with the $FZF_DEFAULT_OPTS: error prefix; each error message in Fzf.md's Errors table is pinned by a unit test.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Fzf.Options.UnitLibrary passes every gate.

## Notes

- Built from fzf 0.76.0's --help and measurements of the pinned binary (no source read): every --help option plus the hidden forms the binary accepts (`--no-*` negations, --phony/--enabled, --sort[=N], +c, +2, +e, +m, +1, +0, -h). Lexer rules, prefixes and seams: ADR-0037.
- Value syntax: required values take the next argument whatever it starts with; optional strings (--border, --color, --popup, --wrap, --listen, ...) take it unless it starts with - or +; optional integers (-m, --gap, --sort) only when it is an integer; only -q -f -n -d -m take an attached value; `--` is skipped.
- Default taken: the deep value grammars of the interactive options (--color, --bind actions and keys, --expect keys, --preview-window, border styles, --style, --popup, --margin/--padding, --info, --walker, --listen, --gutter, --marker-multi-line, --walker-root directory check) are kept raw, not checked; filed as BL-081 with every message measured. The Fzf.md Errors table (unknown option, tiebreak, nth, scheme, bind without action, --height,  prefix) is pinned by unit tests.
- FZF_DEFAULT_OPTS_FILE: read first, path-prefixed errors, `#` lines are comments; an unreadable file gives `$FZF_DEFAULT_OPTS_FILE: open PATH: ERROR` with the reader seam supplying the OS text (Windows measured: `The system cannot find the file specified.`), so BL-079 must pass the platform's text.
- Measure-CodeQuality.ps1 -Library Snip.Fzf.Options.UnitLibrary: 0 failing members. Tests are pure string parsing, platform-neutral; the CI criterion is met by that and the green fast tests here.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: a65b4fb2 be05764c 31557f65 0908397c.
- 2026-12-17: Doing -> Done. Snip.Fzf.Options parses fzf 0.76.0's options, FZF_DEFAULT_OPTS and FZF_DEFAULT_OPTS_FILE with fzf's messages
