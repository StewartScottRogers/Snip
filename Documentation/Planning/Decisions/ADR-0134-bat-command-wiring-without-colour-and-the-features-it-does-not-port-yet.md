# ADR-0134 — snip view wires bat's parts as its controller does, without colour; what it does not do yet answers not yet ported

- **Status:** Accepted
- **Date:** 2026-12-18
- **Decided by:** Claude under Stewart's delegation (BL-111)

## Context

BL-111 composes `Snip.Bat.Options`, `.Paging`, `.Decorations`, `.Syntax` and `.Themes` into `snip view`, translated
from bat 0.27.0's `src/bin/bat/main.rs`, `app.rs` and `src/controller.rs` and `src/printer.rs` (MIT, Bat.md). Every
expected byte was measured with the pinned `bat.exe` (Windows x64) on the fixtures of Bat.md, output to a file.

## Decision

- **Two printers, as bat has.** `SimpleBatPrinter` is bat's SimplePrinter (loop-through: no `--decorations=always`,
  `-f`, `--color=always`, `-n` or `-b`): bytes as read, `-A`, `--sanitize`, `-s` counted over every line read. Undecorated,
  the syntax is checked only when `-l` (or `-A`, as `show-nonprintable`) names one. `DecoratedBatPrinter` is the
  InteractivePrinter without colour: `DecoratedLineContent`, `-s` over lines in range, `TabExpander`, then
  `StylePrinter`. It resolves the theme per input (so an unknown `--theme` warns once per input, as measured) and
  chooses a syntax only for `--strip-ansi=auto`, as bat does without colour.
- **The style components follow `App::forced_style_components`** for standard output not a terminal: nothing unless
  `--decorations=always` or `-f`; `-n`/`-b` force numbers, `--decorations=never` forces nothing, `-p` and the piped
  default keep only `changes,snip` under `--diff`; otherwise `StyleComponentResolver` reads the `--style` lists
  (`BAT_STYLE` arrives as one). `-u` drops the numbers. With no component and no wrapping a line is written as read,
  without the line feed `StylePrinter` would add (`--style=plain` on `q` prints `q`, measured).
- **Width and wrapping.** Without a console bat's width is 79; an offset `--terminal-width` moves it and falls back to
  79 when the result is not positive. `--wrap=auto` wraps by character only when a width was given.
- **Errors.** A runtime error is `\e[31m[bat error]\e[0m: message`, exit 1; an input that fails (missing file,
  directory, unknown syntax) is reported and the next input still prints. The Rust `io::Error` texts are the
  platform's: Windows' were measured; Linux and macOS give `No such file or directory (os error 2)` and bat's own
  `'dd' is a directory.` (input.rs). They come from `DiskBatFiles`, behind the `IBatFiles` seam.
- **Seams.** `BatSystem` carries the environment, the config file reader, `IBatFiles`, the Git line changes reader,
  the working directory, the platform and bat's default directories (`%APPDATA%\bat` and `%LOCALAPPDATA%\bat` on
  Windows; the XDG directories elsewhere, as the etcetera crate gives them).
- **Information texts.** `--version` is `bat 0.27.0 (a1a7917)`. `--help`, `-h` and the four completion scripts are
  embedded from `Snip.Bat.UnitLibrary/Assets` as LF text. The Windows build embeds the scripts with CRLF lines and
  `--completion` adds a line feed, so on Windows each script line ends in CRLF (measured: the bytes' SHA-256 match);
  elsewhere the scripts are written with LF, as bat built from the repository's LF files writes them.
- **Not yet ported answers exit 2** (ADR-0239 has since ported `--diagnostic`, `--acknowledgements`, `--generate-config-file` and `cache` but for `--build`, and BL-298 decorated `--list-languages`) with `snip view: <feature> is not yet ported from bat.`: colour (`-f`,
  `--color=always`, and so highlighting, `-H` and coloured help), `--paging=always` (unless a later `-pp`),
  `--diagnostic`, `--acknowledgements`, `--generate-config-file`, decorated `--list-languages` and the `cache`
  subcommand. Each is a task.

## Consequences

Measured differences left for later tasks (BL-296 has since closed the one in decorated output that keeps escape
sequences, which now writes the active attributes again before each stretch of text as bat's vscreen does):
`--version` after an unknown argument gives clap's error where bat prints the version; `--list-languages` lists the
172 syntaxes Snip may embed of bat's 188 (16 have no licence, ADR-0044). Bat.md's `-A s.txt` row shows the tab as
`├──┤`; the binary prints `├─┤` (a tab after one character, measured again).
