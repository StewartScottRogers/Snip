# ADR-0147 — gdu's terminal listing pads painted text, escapes included

- **Status:** Accepted
- **Date:** 2026-12-18
- **Decided by:** Claude under Stewart's delegation (BL-132)

## Context

gdu 6.0.0 colours its non-interactive listing when standard output is a terminal and `-c` is not
given (`cmd/gdu/app/settings.go`: `colors = !NoColor && Istty` for the stdout frontend).
`internal/stdout/print.go` (MIT, tag v6.0.0) then widens the columns to `%s %23s %s`,
`%s %23s %25s %s` (`-C`) and `%20s %s` (top files, depth, total), and paints with fatih/color's
bold colours: a size's number bold yellow (`orange`), a count's number bold red, a directory's
name or path bold blue. ADR-0058 ported only the plain form.

Measured on 2026-12-18 with the pinned Linux release (`gdu_linux_amd64` from the v6.0.0 release,
in WSL Ubuntu) on a pseudo-terminal: `script -q -e -c "stty -onlcr; TERM=xterm-256color gdu
--config-file <empty> -npa ..." /dev/null`, on Gdu.md's fixtures t and u. `stty -onlcr` keeps the
terminal from turning `\n` into `\r\n`, so the captured bytes are gdu's own. Findings:

- Each painted text is `ESC[<colour>;1m` + text + `ESC[0;22m`: 33 yellow, 31 red, 34 blue.
- Only the number is painted; the unit stays outside (`ESC[33;1m5.9ESC[0;22m KiB`,
  `ESC[31;1m1.2ESC[0;22mk`). A `--no-prefix` number and a `BLOCK_SIZE` count with its suffix
  (`6kB`) are painted whole.
- Go pads by the string's length, escapes included (14 bytes), so a painted size sits in the same
  visible 9-column field as the plain listing, and on path lines (`%20s`) a size longer than 6
  visible characters pushes the path right (`ESC[33;1m6.2ESC[0;22m KiB t`, no padding).
- With `NO_COLOR` set or `TERM=dumb`, fatih/color writes no escape but gdu keeps the wide
  columns: `                  5.9 KiB                         3 /a`.
- The total (`-s`, a file root) prints the name unpainted; top files are files, unpainted; depth
  paints a directory's path blue.

## Decision

- `Snip.Gdu.Report.UnitLibrary/Text/Colour` holds `ColouredTextListingFormatter` (gdu's
  `printItem`, `printItemPath`, `printTotalItem` with colour on), `ColouredSizeText` (gdu's
  coloured `formatSize` and `formatCount`, which split the plain `DiskSizeText` and `ItemCountText`
  results at the unit rather than repeat their arithmetic) and `BoldColourText`, whose `Escaped`
  writes the escapes and whose `Plain` writes none (the `NO_COLOR`/`TERM=dumb` case).
- The plain `TextListingFormatter` is unchanged; the command hub chooses the coloured formatter
  when gdu would colour (standard output a terminal, no `-c`), and `Plain` over `Escaped` when
  `NO_COLOR` is set or `TERM` is `dumb`.
- `--show-symlink-target`'s cyan name is left out with that option (ADR-0058): the scanner keeps no
  link target yet. The progress line gdu writes to a terminal without `-p` is the command's, not
  the formatter's.

## Consequences

Choosing the coloured form at run time (detecting a terminal on standard output, reading `-c`,
`NO_COLOR` and `TERM`) is wiring in `Snip.Gdu.UnitLibrary`, its own task.
