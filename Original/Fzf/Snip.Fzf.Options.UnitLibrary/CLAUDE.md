# Snip.Fzf.Options.UnitLibrary

fzf's command-line options that apply without an interactive terminal. Part of the fzf port behind `snip fuzzy`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Splitting text into words

`FzfShellWordsParser` is the only word splitter of the fzf port (ADR-0206): `FZF_DEFAULT_OPTS` and the
`FZF_DEFAULT_OPTS_FILE` file with `#` comments skipped, and `--with-shell` (from Snip.Fzf.Process) without.
It is translated from junegunn/go-shellwords at the revision fzf 0.76.0's `go.mod` pins (MIT,
Copyright (c) 2017 Yasuhiro Matsumoto).
