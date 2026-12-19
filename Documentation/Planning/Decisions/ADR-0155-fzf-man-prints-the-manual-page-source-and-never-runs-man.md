# ADR-0155 — snip fuzzy --man prints fzf's manual page source and never runs man

- **Status:** Accepted
- **Date:** 2026-12-18
- **Decided by:** Claude under Stewart's delegation (BL-159)

## Context

fzf 0.76.0 embeds the roff source of its manual page (`man/man1/fzf.1`) in its binary. For
`--man`, its `main.go` writes that source to a temporary file and runs `man <file>` with fzf's own
standard input and output; when the temporary file cannot be written or `man` fails (or does not
exist), it prints the source instead and exits 0.

fzf is MIT licensed (ADR-0003, `Original/Fzf/Snip.Fzf.UnitLibrary/CLAUDE.md`), and the manual page
carries that licence in its own leading `.ig` block and closing `LICENSE` section, so embedding
the text keeps the notice with it.

Measured with the pinned release, standard output a file and standard input empty:

- Windows (`fzf-0.76.0-windows_amd64`, no `man` program): the source, 88,609 bytes in 2,475 LF
  lines, starting `.ig` and ending `.SH LICENSE\nMIT\n`, SHA-256
  `622950385b26a28b779cab9e2891b689a79de50d441f5959b92a104935b656ae`, nothing on standard error,
  exit 0.
- Linux under WSL Ubuntu (`fzf-0.76.0-linux_amd64`, with `man` installed): `man`'s rendered text
  (99,537 bytes, starting `fzf(1)`), exit 0. Its bytes depend on the machine's man and groff
  versions, terminal width and locale, not on fzf.

## Decision

`snip fuzzy --man` prints the embedded source (`FzfManualText`), byte for byte what fzf prints
when no `man` program can show it, and exits 0, on every platform. snip does not start `man`:
the rendered text is the local `man` program's output rather than fzf's, so it cannot be pinned,
and starting a child process from a port for that alone is not worth the seam. As with fzf, the
last of `--version`, `--help`, `--man` and the shell script options wins.

## Consequences

- On Windows, and anywhere `man` is absent, `snip fuzzy --man` matches `fzf --man` byte for byte.
- Where `man` is installed, fzf shows the rendered page and snip shows the source; piping snip's
  output to `man -l -` gives the same page.
