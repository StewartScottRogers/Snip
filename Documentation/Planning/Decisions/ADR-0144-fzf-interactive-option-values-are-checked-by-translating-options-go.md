# ADR-0144 — fzf's interactive option values are checked by translating its options.go

- **Status:** Accepted
- **Date:** 2026-12-18
- **Decided by:** Claude under Stewart's delegation (BL-099)

## Context

ADR-0040 left the grammars of fzf's interactive options (`--color`, `--bind`, `--expect`,
`--preview-window`, the border styles, `--style`, `--popup`, `--margin`, `--padding`, `--info`,
`--walker`, `--walker-root`, `--listen`, the signs) kept as given. fzf 0.76.0 rejects malformed values
with exit code 2 whatever the mode, so `snip fuzzy -f Q --color=zz` must too. fzf is MIT (ADR-0003),
so its `src/options.go` at v0.76.0 may be translated; every message was measured on the pinned binary.

## Decision

- Each grammar is a translation of fzf's own function, in its own file of `Snip.Fzf.Options`:
  `FzfKeyNames` (`parseKeyChords`, every key name and `every(N)`), `FzfBindingChecks`
  (`parseKeymap`, `maskActionContents`, `parseActionList` with every action and `isExecuteAction`),
  `FzfColorChecks` (`parseTheme`), `FzfPreviewWindowChecks` (`parsePreviewWindowImpl`),
  `FzfLayoutChecks` (`parseSize`, `parseMargin`, `parseTmuxOptions`), and `FzfValueChecks` for the
  border styles, `--style`, `--info`, `--walker`, `--listen` and `--marker-multi-line`. The checks only
  validate: the values are still kept as given in `InteractiveSettings`.
- fzf checks the pointer, marker and gutter widths once every option is read (`validateOptions`), so
  `FzfSignChecks` runs after the command line and only the last value counts; `--style=minimal` stores
  the space gutter fzf's preset sets. Its messages carry no `$FZF_DEFAULT_OPTS` prefix, as fzf's do not.
- Display widths come from `FzfDisplayWidth`, a copy of the wide-character table bat's port uses
  (one upstream never references another, ADR-0004), counted per grapheme cluster as fzf's uniseg does.
- `--walker-root` takes the next arguments that name directories, through a new `directoryExists`
  parameter of `FzfOptionsParser.Parse`; the three-argument overload passes `Directory.Exists`.
- Regular expressions are plain static `Regex` fields (as ADR-0018), with `\z` for Go's `$`. Go's
  integers are 64-bit where fzf reads sizes, and Go's `ParseFloat` words (`inf`, `infinity`, `nan`)
  are honoured.
- fzf joins an action whose `:` argument runs past a `+` to the next one; the masking before the
  split leaves no `+` after such an argument, so that branch is unreachable and not translated.

## Consequences

Default options written for fzf fail under snip exactly where they fail under fzf. The checks of
`validateOptions` that combine several options (inline borders, `nth` colours, adaptive height with
percent margins, `--scrollbar`, `--spinner`) and `--walker-root=DIR` followed by more directories are
not made yet.
