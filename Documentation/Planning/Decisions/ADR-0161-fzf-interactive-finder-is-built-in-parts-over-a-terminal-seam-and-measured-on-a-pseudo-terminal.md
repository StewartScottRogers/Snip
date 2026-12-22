# ADR-0161 — fzf's interactive finder is built in parts over a terminal seam and measured on a pseudo-terminal

- **Status:** Accepted
- **Date:** 2026-12-18
- **Decided by:** Claude under Stewart's delegation (BL-161)

## Context

`snip fuzzy` without `-f` reports not yet ported (BL-079). fzf 0.76.0's finder is a full-screen
program: raw keyboard input, a screen drawn with ANSI escapes, resizing, borders, a preview window that
runs commands, about 150 actions, history, a directory walker and an HTTP `--listen` server. fzf is MIT
(ADR-0003, Fzf.md), so `src/terminal.go`, `src/tui/`, `src/reader.go`, `src/history.go`, `src/proc.go` and
the rest may be translated; the pinned binary decides what is correct (ADR-0002). Snip allows the BCL and
nothing else (root CLAUDE.md), holds each library to 100% line and branch coverage, and never touches the
network.

Measured on 2026-12-18 with the pinned Linux release (`fzf-0.76.0-linux_amd64`, WSL Ubuntu) on a
pseudo-terminal: `(sleep 1; printf 'ma'; sleep 0.5; printf '\r') | script -q -e -c "stty rows 10 cols 40
-onlcr; TERM=xterm-256color FZF_DEFAULT_OPTS= ./fzf --no-color < in.txt" /dev/null`, `in.txt` three lines
(`src/main.rs`, `src/lib.rs`, `README.md`). fzf exited 0 and wrote `src/main.rs` to the pty after
`ESC[?1049l` (leave the alternate screen). Before drawing it sent `ESC[?1049h` (enter), `ESC[?2026h`
(synchronized output), `ESC[?7l` (no wrap), `ESC[6n` twice (cursor position request, never answered here:
fzf went on after its wait), and each frame is a cell diff (`ESC[9A`, `ESC[1B`, `ESC[G`, `\r`) written inside
`ESC[?2026h`/`ESC[?2026l`. With no controlling terminal (`setsid`, standard input a file) fzf wrote
`inappropriate ioctl for device` to standard error.

## Decision

**Parts.** The finder is new libraries under `Original/Fzf/`, each with its `.UnitTests` twin, each held to
the full gates, none referencing another upstream (ADR-0004). `Snip.Fzf.UnitLibrary` only wires them.

| Library | Holds | References |
|---|---|---|
| `Snip.Fzf.Terminal` | The `IFzfTerminal` seam; screen frame model (cells, styles, colours); key and mouse event decoder; the `AnsiScreen` emulator (bytes to frame) and the frame writer (frame diff to bytes); a scripted fake; the real Unix and Windows terminals | none |
| `Snip.Fzf.Session` | Items, the query editor, the live matcher over `FzfQuery` and the ranking, cursor, marks, `--track`; one partial class per concern | Options, Query, Algorithm, Filter |
| `Snip.Fzf.Process` | `IFzfProcessRunner`, shell choice, `FZF_*` environment, placeholder expansion (`{}`, `{+}`, `{q}`, `{n}`, `{1}`, `{s}`, `{r}`, `{fzf:...}`) | Options |
| `Snip.Fzf.Source` | Standard input reader (`--read0`, `--sync`), the walker over `Snip.Walk`, `FZF_DEFAULT_COMMAND` and `reload` sources | Process, Options, Walk |
| `Snip.Fzf.Render` | Theme, borders, margin and padding, section layout, list rows, input and info, header and footer, the preview window: state to frame | Terminal, Session, Options |
| `Snip.Fzf.Actions` | The keymap, events and the action catalogue, each action one file registered by one line | Session, Process, Options |
| `Snip.Fzf.Finder` | The event loop, history, the preview runner, execute and become, exit semantics | all of the above |

`Snip.Fzf.Options` first returns typed values from the interactive checks of ADR-0144 (colour theme,
preview window, margin, padding, border, info, walker, bindings), so the parts translate no grammar twice.
`Snip.Fzf.Filter`'s ranking becomes public for the matcher.

**Terminal seam.** Everything above `IFzfTerminal` is pure: render returns a frame, the writer turns frame
diffs into escapes, the decoder turns bytes into key events, and units drive a scripted terminal. The real
terminals are the only code behind `[ExcludeFromCodeCoverage]` (as `EzaConsole`, with a justification) and
are verified by the pty differential tests. The finder talks to the controlling terminal, not standard
input or output (which carry candidates and the selection): `/dev/tty` on Unix, `CONIN$` and `CONOUT$` on
Windows.
- Unix: raw mode by running `stty` against `/dev/tty` and restoring the saved settings (termios structs
  differ across Linux and macOS, so no P/Invoke); resize by `PosixSignalRegistration` for `SIGWINCH`.
- Windows: `SetConsoleMode` through P/Invoke of `kernel32` (BCL `System.Runtime.InteropServices`) with
  virtual-terminal input and output on, so both platforms deliver the same escape sequences to one decoder;
  resize by polling `Console.WindowWidth` and `WindowHeight`.

**Measuring and differential tests.** A harness task drives the pinned fzf and `snip fuzzy` in turn under
`script` in a fixed size (`stty rows R cols C -onlcr`, `TERM=xterm-256color`), feeding timed keys and
answering `ESC[6n`. Raw bytes cannot be compared: fzf batches redraws by timing and its cursor position
wait is a timeout. Each side's bytes go through `AnsiScreen`, and the test compares the final screen
(characters, colours, attributes), standard output and the exit code. Intermediate frames are not compared
except at a named wait point. The tests run on Linux only (`script`'s flags differ on macOS, Windows has
none); elsewhere they end Inconclusive, as duff's and csvkit's do. On Windows a developer measures in WSL.

**`--listen`.** Snip never touches the network, so the HTTP server is not ported. `--listen` and
`--listen-unsafe` stay validated by ADR-0144; an interactive run given either exits 2 with a message on
standard error saying snip does not open a network port, rather than ignoring it, since a script that waits
on the port would hang. `FZF_API_KEY` and `FZF_PORT` are then unused. A later decision may add a
loopback-only server; none is planned.

**Child processes.** `--preview`, `execute`, `execute-silent`, `become`, `reload`, `transform` and
`FZF_DEFAULT_COMMAND` run through `IFzfProcessRunner`; units use a scripted runner. `become` runs the
command with the inherited terminal and the finder then exits with its exit code (Windows cannot replace a
process); 126 and 127 are returned as fzf documents them. `execute` leaves the alternate screen, restores
cooked mode, runs, and redraws.

**`--tmux` and `--popup`.** Parsed and validated; the finder runs in the current terminal. The harness task
measures what fzf does with them outside tmux before this is pinned.

**No terminal.** The Api and MCP hosts and a redirected `snip` have no terminal. The wiring task measures
what fzf prints and returns when `/dev/tty` cannot be opened and matches it.

**Parallel work.** Each action, each layout concern and each theme part is its own file; the action
catalogue finds its action groups by reflection over the assembly, so no shared list exists; session state is split by concern with
a file per concern, so tasks name disjoint files.

## Consequences

The board gets 46 tasks, BL-394 to BL-393; BL-383 makes `FzfCommand` run the finder when `-f` is absent and
BL-385 to BL-387 are the differential tests. Interactive behaviour is verified by unit tests against a scripted terminal and,
on Linux, by differential tests against fzf on a pseudo-terminal; Windows and macOS rely on the unit tests
and on the real terminals being thin. fzf's `--listen` is a stated difference.

Settled by BL-383 (2026-12-22):

- **`--listen`.** `snip fuzzy` without `-f` given `--listen` or `--listen-unsafe`, and no later `--no-listen`, exits 2 and
  writes to standard error: `snip fuzzy does not support --listen or --listen-unsafe: snip never opens a network port`.
  `--help` is fzf's text with one line added that says so.
- **No terminal.** Measured on the pinned fzf: exit 2 with `inappropriate ioctl for device` on Linux (`setsid`, standard
  input a file or `/dev/null`) and `The handle is invalid.` on Windows (a process without a console). `-1` or `-0` that
  settles the outcome first needs no terminal. Snip gives the same. macOS was not run; it gets Linux's text.
- **Which runs get the terminal.** Only those that read the process's own standard input, which the `snip` executable passes.
  The .NET API and the MCP server pass a text, and so get the no-terminal answer even when their process has a terminal.
- **`--tmux` and `--popup`.** Outside tmux fzf writes the same bytes with and without them, as snip does. Inside tmux or
  Zellij fzf opens a popup; snip draws in the current terminal.
