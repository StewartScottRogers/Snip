# fzf (`snip fuzzy`)

Upstream: <https://github.com/junegunn/fzf>, pinned at v0.76.0 in `UpstreamVersions.json`.

## Licence

fzf is under the MIT licence, confirmed at tag v0.76.0 on 2026-12-17 from:

- `LICENSE`: "The MIT License (MIT)", "Copyright (c) 2013-2026 Junegunn Choi", followed by the
  standard MIT permission and warranty text.

The repository root has no `NOTICE` file at that tag. GitHub's detection also names MIT.

Snip takes fzf under the MIT licence, the same licence as Snip's own code. The attribution this
requires is in `Original/Fzf/Snip.Fzf.UnitLibrary/CLAUDE.md`.

## How the port is made

**The port may read fzf's source** (Go) and translate it to C#. ADR-0003 asks for the licence to be
confirmed first, and it is, above; the MIT licence allows a derived work that keeps its copyright
and permission notice. The fzf 0.76.0 binary, not the source, decides what the correct output and
exit codes are (ADR-0002).

fzf is an interactive full-screen program. Without a terminal it waits for one (measured: `fzf -q
main < file` with no TTY did not return in 5 seconds), so differential tests and the first port
cover the headless mode, `-f`/`--filter`, which reads candidates from standard input, prints the
ranked matches and exits. The interactive finder (layout, borders, preview, bindings, the HTTP
`--listen` server, shell integration scripts) is planned in "Interactive finder" below, filed as its own tasks when the
headless port is done.

## Measurements

Measured on 2026-12-17 with the pinned fzf 0.76.0 release (`fzf.exe`, Windows x64, from the cache
`Get-UpstreamBinaries.ps1` fills; `fzf --version` prints `0.76.0 (96b2a980)`), output to a pipe,
standard input a file of five lines: `src/main.rs`, `src/sub/lib.rs`, `docs/readme.md`,
`data.json`, `Main.go`. Run from Git Bash with `MSYS_NO_PATHCONV=1`, so `/` reached fzf unchanged.

### Filter mode (`-f`, `--filter=STR`)

| Command line | Output (one line each) | Exit |
|---|---|---|
| `-f main` | `Main.go`, `src/main.rs` (smart case: a lower-case query ignores case; ties broken by length) | 0 |
| `-f Main` | `Main.go` (an upper-case letter makes the match case-sensitive) | 0 |
| `-f main -i` / `-f main +i` | both lines / only `src/main.rs` | 0 |
| `-f mn` | `Main.go`, `src/main.rs` (fuzzy: characters in order, gaps allowed) | 0 |
| `-e -f mn` | nothing (exact match) | 1 |
| `-f zzz` | nothing | 1 |
| `-f "'rs"` | `src/main.rs`, `src/sub/lib.rs` (`'` exact term) | 0 |
| `-f '^src'` / `-f '.rs$'` | the two `src/` lines (prefix / suffix terms) | 0 |
| `-f '!rs'` | `docs/readme.md`, `data.json`, `Main.go` (inverse term; input order kept) | 0 |
| `-f 'json \| md'` | `data.json`, `docs/readme.md` (OR term) | 0 |
| `-f '('` | nothing (a query is never a regular expression) | 1 |
| `-f rs --scheme=path` | `src/sub/lib.rs`, `src/main.rs` (the path scheme ranks the file-name match first) | 0 |
| `-f rs --no-sort`, `-f rs --tiebreak=index` | `src/main.rs`, `src/sub/lib.rs` | 0 |
| `-f main --tac` | `Main.go`, `src/main.rs` | 0 |
| `-f main --print0` | `Main.go` NUL `src/main.rs` NUL | 0 |
| `-f main --print-query` | `main`, then the matches | 0 |
| `-f m -n 2 -d /` | `src/main.rs`, `docs/readme.md` (match only field 2) | 0 |
| `-f main --with-nth=2.. -d /` | `src/main.rs` | 0 |
| `-f main --accept-nth=1 -d /` | `Main.go`, `src` (prints only field 1, delimiter removed) | 0 |
| `-f main --header-lines=1` | `Main.go` (the first input line is a header, not a candidate) | 0 |
| `-f main --tail=1` | `Main.go` (only the last input line is kept) | 0 |
| `-f zzz -0`, `-f main -1`, `-f main -m`, `--expect=ctrl-a`, `--ansi`, `--disabled` | as without the option | as without |

### Errors

Every error goes to stderr as one line, with no `fzf:` prefix, and exits 2:

| Command line | stderr |
|---|---|
| `--nope` | `unknown option: --nope` |
| `-f x --tiebreak=bogus` | `invalid sort criterion: bogus` |
| `-f x -n abc` | `invalid format: abc` |
| `-f x --scheme=bad` | `invalid scoring scheme: bad (expected: default\|path\|history)` |
| `-f main --bind=bad` | `bind action not specified: bad` |
| `-f main --height=abc` | `not a valid integer: abc` |
| `FZF_DEFAULT_OPTS=--nope fzf -f rs` | `$FZF_DEFAULT_OPTS: unknown option: --nope` |

## Options

`fzf --help` at 0.76.0 lists these groups. **Headless** marks the options that change what
`--filter` prints or its exit code, the first port's scope; the rest drive the interactive finder.

| Group | Options | Headless |
|---|---|---|
| Search | `-e/--exact`, `+x/--no-extended`, `-i/--ignore-case`, `+i/--no-ignore-case`, `--smart-case`, `--scheme=default\|path\|history`, `-n/--nth`, `--with-nth`, `--accept-nth`, `-d/--delimiter`, `+s/--no-sort`, `--literal`, `--tail`, `--disabled`, `--tiebreak=length\|chunk\|pathname\|begin\|end\|index` | yes |
| Input/output | `--read0`, `--print0`, `--ansi`, `--sync` | yes |
| Scripting | `-q/--query`, `-1/--select-1`, `-0/--exit-0`, `-f/--filter`, `--print-query`, `--expect` | yes |
| List | `--tac`, `-m/--multi` | yes |
| Header | `--header-lines` | yes |
| Help | `--version`, `--help`, `--man` | yes |
| Global style | `--style`, `--color`, `--no-color`, `--no-bold` | parsed, no effect |
| Display, layout | `--height`, `--min-height`, `--popup`/`--tmux`, `--layout`, `--margin`, `--padding`, `--border`, `--border-label`, `--border-label-pos` | parsed, no effect |
| List section | `--highlight-line`, `--cycle`, `--wrap`, `--wrap-sign`, `--no-multi-line`, `--raw`, `--track`, `--id-nth`, `--gap`, `--gap-line`, `--freeze-left`, `--freeze-right`, `--keep-right`, `--scroll-off`, `--no-hscroll`, `--hscroll-off`, `--jump-labels`, `--gutter`, `--gutter-raw`, `--pointer`, `--marker`, `--marker-multi-line`, `--ellipsis`, `--tabstop`, `--scrollbar`, `--no-scrollbar`, `--list-border`, `--list-label`, `--list-label-pos` | parsed, no effect |
| Input section | `--no-input`, `--prompt`, `--info`, `--info-command`, `--spinner`, `--no-spinner`, `--separator`, `--no-separator`, `--ghost`, `--filepath-word`, `--input-border`, `--input-label`, `--input-label-pos` | parsed, no effect |
| Preview | `--preview`, `--preview-window`, `--preview-border`, `--preview-label`, `--preview-label-pos`, `--preview-wrap-sign` | parsed, no effect |
| Header, footer | `--header`, `--header-first`, `--header-border`, `--header-lines-border`, `--header-label`, `--header-label-pos`, `--footer`, `--footer-border`, `--footer-label`, `--footer-label-pos` | parsed, no effect |
| Binding | `--bind` (a malformed binding is still an exit-2 error) | parsed, validated |
| Advanced | `--with-shell`, `--listen`, `--listen-unsafe` | interactive only |
| Directory traversal | `--walker`, `--walker-root`, `--walker-skip` (used when standard input is a terminal and `FZF_DEFAULT_COMMAND` is unset) | interactive only |
| History | `--history`, `--history-size` | interactive only |
| Shell integration | `--bash`, `--zsh`, `--fish`, `--nushell` (print a script and exit 0; the same bytes on Windows and Linux, ADR-0158) | yes |

"Parsed, no effect" is the expectation for these under `--filter`, measured so far only for
`--height` (accepted and checked: `--height=abc` is an exit-2 error) and `--bind`; the options task
measures each against the pinned binary before pinning it.

## Exit codes

From the man page's EXIT STATUS (`fzf --man`), with 0, 1 and 2 measured above:

| Code | Meaning |
|---|---|
| 0 | Normal exit: at least one match (with `--filter`), or a selection |
| 1 | No match |
| 2 | Error (bad option or value) |
| 126 | Permission denied from a `become` action (interactive) |
| 127 | Invalid shell command for a `become` action (interactive) |
| 130 | Interrupted with CTRL-C or ESC (interactive) |

## Environment variables

| Variable | Effect | Measured |
|---|---|---|
| `FZF_DEFAULT_OPTS` | Options read before the command line. An error in it is reported with the `$FZF_DEFAULT_OPTS: ` prefix, exit 2. Split into words by shell-like rules: an unquoted `;`, `&`, `\|`, `<` or `>` ends the options, `#` before a word starts a comment, an unclosed quote or a bare `(` is an error (ADR-0206). | yes |
| `FZF_DEFAULT_OPTS_FILE` | A file of default options, read like `FZF_DEFAULT_OPTS`: a file holding `--tac` made `-f rs --no-sort` print `src/sub/lib.rs` before `src/main.rs`. | yes |
| `FZF_DEFAULT_COMMAND` | The command fzf runs for candidates when standard input is a terminal. | man page |
| `FZF_API_KEY` | API key the `--listen` server requires. | man page |
| `NO_COLOR` | Turns colours off (interactive display). | man page |
| `SHELL` | Shell for `FZF_DEFAULT_COMMAND`, `--preview` and `execute` actions on Linux and macOS. | man page |

fzf also exports `FZF_*` variables (`FZF_QUERY`, `FZF_LINES`, `FZF_PREVIEW_LINES` and others) to
the child processes it starts; they matter only to the interactive finder.

## Interactive finder (the plan, ADR-0161)

`snip fuzzy` without `-f` is the interactive finder. It is built in seven libraries under
`Original/Fzf/`, each with a `.UnitTests` twin, planned as BL-394 to BL-393. Every part is tested
without a terminal; the real terminal is the one thin, excluded piece.

| Library | Does | Tested by | Tasks |
|---|---|---|---|
| `Snip.Fzf.Options` (existing) | Typed interactive values: repeated options, colours, borders, info, walker, preview window, sizes, bindings | unit tests on option strings | BL-389 to BL-392 |
| `Snip.Fzf.Filter` (existing) | Ranking made public for the live matcher | existing tests | BL-393 |
| `Snip.Fzf.Terminal` | `IFzfTerminal` seam, `ScreenFrame` model, input decoder (keys, mouse, paste, cursor report), `AnsiScreen` emulator, frame writer, inline mode, the real Unix and Windows terminals | `ScriptedTerminal`; `AnsiScreen` replays bytes into cells | BL-394 to BL-353 |
| `Snip.Fzf.Session` | Items, query editor, live matcher, cursor, marks, `--track` | plain objects, manual clock | BL-354 to BL-356 |
| `Snip.Fzf.Process` | `IFzfProcessRunner`, shell and quoting, `FZF_*` variables, placeholders | `ScriptedProcessRunner` | BL-357, BL-358 |
| `Snip.Fzf.Source` | Standard input reader, directory walker, `FZF_DEFAULT_COMMAND` and `reload` | scripted streams, tree, runner | BL-359 to BL-361 |
| `Snip.Fzf.Render` | Theme, borders, layout, list, input, info, header, footer, preview painters: state to `ScreenFrame` | frames compared cell by cell | BL-362 to BL-368 |
| `Snip.Fzf.Actions` | Keymap, events, about 150 actions (one file each, found by reflection), mouse, a check that every action has a handler | unit tests per group | BL-369 to BL-377 |
| `Snip.Fzf.Finder` | Event loop, exit semantics, history, preview runner, execute and become, run-time settings | scripted terminal, manual clock, scripted runner | BL-378 to BL-382 |
| `Snip.Fzf.UnitLibrary` | Runs the finder when `-f` is absent; refuses `--listen` | injected seams | BL-383 |
| Conformance | `PtyDriver` and three differential test classes | pinned fzf on a pseudo-terminal (Linux) | BL-384 to BL-387 |
| Documentation | This file's measurements and scope | review | BL-388 |

### How the finder is measured and compared

The terminal is measured by running the pinned Linux fzf under `script` in WSL or on Linux:
`script -q -e -c "stty rows R cols C -onlcr; TERM=xterm-256color <fzf ...>" /dev/null`, keys fed to
`script`'s standard input after fixed waits. Measured on 2026-12-18 with fzf 0.76.0, a three-line
input at 40 by 10: fzf enters the alternate screen (`ESC[?1049h`), turns on synchronized output
(`ESC[?2026h`) and sends `ESC[6n` before it draws, redraws as cell diffs, and on Enter leaves the
alternate screen and writes the selection to standard output (`src/main.rs`, exit 0). With no
controlling terminal it wrote `inappropriate ioctl for device` to standard error. Raw bytes depend
on timing, so the differential tests compare the final screen cells from `AnsiScreen`, standard
output and the exit code, on Linux only (other systems end Inconclusive).

### Decisions the plan records

- `--listen` and `--listen-unsafe` are validated but an interactive run refuses them with exit 2:
  Snip never touches the network. `FZF_API_KEY` and `FZF_PORT` are unused.
- `--preview`, `execute`, `become`, `reload`, `transform` and `FZF_DEFAULT_COMMAND` run through
  `IFzfProcessRunner`; `become` exits with the child's code.
- `--tmux` and `--popup` are parsed; the finder runs in the current terminal.
- Raw mode is `stty` on `/dev/tty` on Unix and `SetConsoleMode` on `CONIN$` on Windows, both
  delivering VT sequences to one decoder.
- `--man` (BL-159) and the shell integration scripts (BL-160) are separate tasks and do not wait
  for the finder.
