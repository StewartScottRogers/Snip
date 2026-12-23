# ADR-0206 — fzf text is split into words by one parser, in Snip.Fzf.Options

- **Status:** Accepted
- **Date:** 2026-12-22
- **Decided by:** Claude under Stewart's delegation (BL-398)

## Context

fzf 0.76.0 splits `FZF_DEFAULT_OPTS`, the `FZF_DEFAULT_OPTS_FILE` file and, on Unix, `--with-shell` with one library,
junegunn/go-shellwords. Snip had two splitters: a translation of it in Snip.Fzf.Process for `--with-shell`, and a
simpler one in Snip.Fzf.Options that did not stop at `;&|<>`, refuse `(` or read `\t` as a tab. Measured on Windows and
on Linux (WSL 2) with the same answers, fzf also skips `#` comments in the default options: the variable as well as the
file, after other words as well as on their own line. `--with-shell` goes through the same parser with comments off.

## Decision

- **`FzfShellWordsParser` is the one splitter**, with a `skipsComments` argument for the only difference between the uses.
- **It lives in Snip.Fzf.Options, internal, and Snip.Fzf.Process references that library.** Options references no other
  fzf part, so there is no cycle. ADR-0004 keeps `Shared/` for code several upstreams need, and only fzf needs this; a
  library of its own would hold one class.

## Consequences

- Snip no longer removes comment lines from the file before splitting it, so a line starting with `#` inside a quoted
  value is kept, as fzf keeps it. This replaces ADR-0040's sentence on comment lines.
- A change to the splitter rebuilds both libraries.
