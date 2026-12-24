# ADR-0020 — fd's colours come from LS_COLORS or fd's own table, as fd 10.5.2 prints them

- **Status:** Accepted; amended by ADR-0324 (links, modes, `0`, and styles that are missing or invalid)
- **Date:** 2026-12-16
- **Decided by:** Claude under Stewart's delegation (BL-042)

## Context

fd 10.5.2 colours each result with `--color always`. Measured on Windows on 2026-12-16 with the
pinned release:

- The parent (everything up to and including the last separator, `./` included when it is
  kept) is painted with the directory colour, the name with its own colour, and a directory's
  trailing separator with the directory colour again, each as `ESC[<style>m…ESC[0m`. A plain
  style prints the text with no escape bytes. `--format` output is never coloured.
- With `LS_COLORS` unset, fd uses its own table (vivid's molokai theme). Its text was copied
  byte for byte from the release binary: it holds a newline after `*.xml=0;` and one at the end,
  so `x.xml` and `x.CFUserTextEncoding` print plain, as measured.
- With `LS_COLORS` set (even empty), directories default to `1;34`; a given `di=` overrides it.
- A file takes the last `*suffix` entry its name ends with (`*.gz=36:*.tar.gz=31` gives
  `a.tar.gz` 31; the reverse order gives 36), compared ignoring case unless two entries differ
  only by case (then those compare exactly). No suffix match falls back to `fi`.
- A style with a code that is not 0–255 (`31;zz`, `38;5;300`, `32\n`) prints plain. Styles are
  rendered attributes first (1,2,3,4,5,7,8,9; 6 becomes 5), then background, then foreground;
  90–97 become `38;5;8`–`38;5;15` and 100–107 `48;5;8`–`48;5;15`; `0` resets what came before.

## Decision

`Snip.Fd.Output` holds `FdColourStyle` (one style), `FdColourTable` (the table and its
matching), `FdColourDefaults` (fd's table as the binary holds it) and `FdColourText` (the
escape bytes); `FdResultFormatter` takes an optional table and paints when it is given.

Executables cannot be measured on Windows (fd colours `run.exe` by its suffix there). On Linux
and macOS an executable file takes `ex` ahead of any suffix, as GNU ls does, and the built-in
`ex` is `01;32`, dircolors' default; the caller says whether a file is executable.

## Consequences

The formatter's colour bytes are pinned by unit tests; choosing when colour is on (`--color`,
a terminal, `LS_COLORS` from the environment) is left to the command (BL-045).
