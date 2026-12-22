---
id: BL-464
title: Accept and refuse the field expressions fzf does in --nth, --with-nth and --accept-nth
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-163]
touches: [Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfFieldExpressions.cs, Original/Fzf/Snip.Fzf.Options.UnitTests/FzfFieldExpressionsTests.cs, Original/Fzf/Snip.Fzf.Finder.UnitTests/Settings/FzfNthTextTests.cs]
requirement: none
created: 2026-12-21
completed: 2026-12-22
---
# BL-464 — Accept and refuse the field expressions fzf does in --nth, --with-nth and --accept-nth

## Goal

snip fuzzy accepts and refuses the values of --nth, --id-nth, --with-nth and --accept-nth that fzf 0.76.0 does, with its messages.

## Context

Found by BL-163. `FzfFieldExpressions` differs from fzf's `ParseRange`, `splitNth` and `nthTransformer` (`src/tokenizer.go`, `src/options.go`, MIT, ADR-0003). Measured on 2026-12-21, input `a:b`, `-d : -f a`:

| Option | fzf 0.76.0 | snip |
|---|---|---|
| `--nth=-3..1` | `invalid format: -3..1`, 2 | `a:b`, 0 |
| `--id-nth=-2..1` | `invalid format: -2..1`, 2 | `a:b`, 0 |
| `--accept-nth=-3..1` | `invalid format: -3..1`, 2 | `a`, 0 |
| `--accept-nth=0` (also `1,` and `,`) | `invalid format: 0`, 2 | `template should include at least 1 placeholder: 0`, 2 |
| `--accept-nth={0}` (also `{,}`) | an empty line, 0 | `template should include at least 1 placeholder: {0}`, 2 |
| `--accept-nth=9999999999` | an empty line, 0 | `template should include at least 1 placeholder: 9999999999`, 2 |

A range from a negative index to a positive one is invalid; `2..1` and `-1..-2` are valid and empty. A value of only `0-9 , - .` characters is a range list, never a template; a template needs only a placeholder of those characters, valid or not, or `{n}`. `FzfFieldTemplate` in Snip.Fzf.Filter already fills such templates as fzf does.

## Acceptance criteria

- [x] FzfFieldExpressionsTests pins every row of the table above, for both --with-nth and --accept-nth where the option is one of them.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Fzf.Options.UnitLibrary passes every gate.

## Notes

BCL survey: `long.TryParse` for 64-bit indexes, `System.Text.RegularExpressions` for the two character tests.

- `touches` widened to `FzfNthTextTests.cs`, agreed with the coordinating session: one row parsed `--nth=-1..3`, which fzf refuses and snip now refuses too. It is now `-1..-2`, for which fzf 0.76.0 exports `FZF_NTH` as `-1` (measured on Linux), the same branch of `FzfNthText`.
- Measured on fzf 0.76.0: an index past 32 bits is accepted and one past 64 bits is `invalid format`; `+1` is `invalid format` for `--nth` and a template without a placeholder for `--with-nth` and `--accept-nth`, as is an empty value.
- `snip fuzzy` and fzf gave the same exit code, stdout and stderr for 20 command lines, every row of the table among them.

## Log

- 2026-12-21: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: eacff307 0908397c.
- 2026-12-22: Doing -> Done. snip fuzzy accepts and refuses --nth, --id-nth, --with-nth and --accept-nth values as fzf 0.76.0 does, with its messages.
