# fzf (`snip fuzzy`)

Upstream: <https://github.com/junegunn/fzf>, pinned at v0.76.0 in `UpstreamVersions.json`.

## Licence

fzf is under the MIT licence, confirmed at tag v0.76.0 on 2026-12-17 from:

- `LICENSE`: "The MIT License (MIT)", "Copyright (c) 2013-2026 Junegunn Choi", followed by the
  standard MIT permission and warranty text.

The repository root has no `NOTICE` file at that tag. GitHub's detection also names MIT.

Snip takes fzf under the MIT licence, the same licence as Snip's own code. The attribution this
requires is in `Original/Fzf/Snip.Fzf.UnitLibrary/CLAUDE.md`.

### The module behind column widths

fzf measures columns with `github.com/rivo/uniseg`, which `go.mod` at tag v0.76.0 and the pinned `fzf.exe` give as v0.4.7. Licence
confirmed on 2026-12-23 (BL-643): **MIT**, "Copyright (c) 2019 Oliver Kuederle", from `LICENSE.txt` in
<https://proxy.golang.org/github.com/rivo/uniseg/@v/v0.4.7.zip>.

One table is taken from it: the characters of ambiguous East Asian width (`FzfAmbiguousWidthRanges`, the `prA` ranges of
`eastasianwidth.go`, for `--ambidouble`). Otherwise none of its code or tables was found in Snip: `FzfDisplayWidth` splits text with .NET's `StringInfo` and holds a short list of wide
ranges, where uniseg has its own segmentation and Unicode's whole width table. Where that list came from is **not known**, so uniseg's
notice is in `THIRD-PARTY-NOTICES.txt`, with that of the Unicode data the ranges follow (`Miller.md`, "Unicode's width data").

## How the port is made

**The port may read fzf's source** (Go) and translate it to C#. ADR-0003 asks for the licence to be
confirmed first, and it is, above; the MIT licence allows a derived work that keeps its copyright
and permission notice. The fzf 0.76.0 binary, not the source, decides what the correct output and
exit codes are (ADR-0002).

`snip fuzzy` has fzf's two modes. With `-f`/`--filter` it reads candidates, from standard input
unless "Where the candidates come from under `-f`" below says otherwise, prints the ranked matches and exits, with no terminal. Without `-f` it is the
interactive finder on the controlling terminal ("Interactive finder" and "Interactive measurements"
below); fzf waits for a terminal there (measured: `fzf -q main < file` with no TTY did not return in
5 seconds).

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

### Control characters in the output

Without `--ansi` the lines are printed as they were read. `--ansi` takes whole escape sequences out, and fzf leaves the following (measured with
`--ansi -f ''`). Snip prints the same bytes, also at a terminal, because the output is the chosen line itself (ADR-0415):

| Line | Printed |
|---|---|
| `]0;title BEL x ESC` (blank only before `x`) with `--accept-nth=2,1` or `--accept-nth={2}{1}` | `x ESC ]0;title BEL` without the blanks: a live title command |
| `a ESC LF b` with `--read0` | the same |
| `a U+009B 2Jb`, `a U+009D 0;t U+009C b` | the same |
| `a ESC ]0; BEL b U+0001 CR c` | without the `ESC ]` |

The finder's list draws no control character (`FzfHostileTextTests`).

### Where the candidates come from under `-f`

Measured on 2026-12-23 with fzf 0.76.0 on Linux, the terminal cases under `script`. The first that applies is read, and the others
are not touched:

1. The last `reload` or `reload-sync` bound to `start`, unless its command is empty.
2. Standard input, when it is not a terminal.
3. `FZF_DEFAULT_COMMAND`, when it is set and not empty.
4. The directory walker.

A command runs through the shell exactly as written: `{q}`, `{}` and other placeholders are not replaced and no `FZF_*` variable is
added. Its standard input is empty and its standard error is dropped. What it printed is filtered whatever its exit code, so a command
that fails, prints nothing or has no shell to run it gives exit 1, with nothing on standard error. `--read0`, `--tac`, `--no-sort`,
`--header-lines` and `--tail` apply to its output. A SIGINT or SIGTERM sent to fzf leaves the command running.

snip gave the same output, exit codes and standard error in every case compared: 58 on Linux, and 26 on Windows, each of
those with a `reload` (`cmd`, `powershell` and an MSYS `bash`).

### When `-f` prints

Measured on 2026-12-24 with fzf 0.76.0 on Linux and Windows, lines sent at 0 and 2 seconds and the end at 4. With `--no-sort` and neither
`--tac` nor `--sync`, each match is printed as its line is read, from standard input and from a `start:reload` or `start:reload-sync`
command, and `--tail` is ignored. That stays so with `--read0`, `--print0`, `--header-lines`, `--with-nth`, `--nth`, `--accept-nth`,
`--ansi`, `-0`, `-1`, `-m`, `--tiebreak`, an empty query and a query of only inverse terms; `--print-query` prints the query at once. A last
line without an end is matched when the input ends. In every other case, a query of only inverse terms or `--tiebreak=index` included,
nothing is printed before the input has ended. snip gave the same pieces at the same times in 35 cases on Linux.

When the reader of the output goes, fzf on Linux ends at its next match (141) and on Windows goes on until its input ends. snip ends
at its next match on both, with exit code 0, and stops the command it started (ADR-0425).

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

`fzf --help` at 0.76.0 lists these groups. **Under `-f`** says whether a group changes what
`--filter` prints or its exit code; **Without `-f`** says what the interactive finder does with it.
"Checked" means a bad value is an exit-2 error and a good one changes nothing. "Applied" is
subject to "Known gaps" below.

| Group | Options | Under `-f` | Without `-f` |
|---|---|---|---|
| Search | `-e/--exact`, `+x/--no-extended`, `-i/--ignore-case`, `+i/--no-ignore-case`, `--smart-case`, `--scheme=default\|path\|history`, `-n/--nth`, `--with-nth`, `--accept-nth`, `-d/--delimiter`, `+s/--no-sort`, `--literal`, `--tail`, `--disabled`, `--tiebreak=length\|chunk\|pathname\|begin\|end\|index` | yes | applied |
| Input/output | `--read0`, `--print0`, `--ansi`, `--sync` | yes | applied |
| Scripting | `-q/--query`, `-1/--select-1`, `-0/--exit-0`, `-f/--filter`, `--print-query`, `--expect` | yes | applied |
| List | `--tac`, `-m/--multi` | yes | applied |
| Header | `--header-lines` | yes | applied |
| Help | `--version`, `--help`, `--man` | yes | print and exit |
| Global style | `--style`, `--color`, `--no-color`, `--no-bold` | checked | applied |
| Display, layout | `--height`, `--min-height`, `--popup`/`--tmux`, `--layout`, `--margin`, `--padding`, `--border`, `--border-label`, `--border-label-pos` | checked | applied; `--popup`/`--tmux` open a tmux or Zellij popup on Linux and macOS, and on Windows the finder draws in the current terminal (ADR-0538) |
| List section | `--highlight-line`, `--cycle`, `--wrap`, `--wrap-sign`, `--no-multi-line`, `--raw`, `--track`, `--id-nth`, `--gap`, `--gap-line`, `--freeze-left`, `--freeze-right`, `--keep-right`, `--scroll-off`, `--no-hscroll`, `--hscroll-off`, `--jump-labels`, `--gutter`, `--gutter-raw`, `--pointer`, `--marker`, `--marker-multi-line`, `--ellipsis`, `--tabstop`, `--scrollbar`, `--no-scrollbar`, `--list-border`, `--list-label`, `--list-label-pos` | checked | applied |
| Input section | `--no-input`, `--prompt`, `--info`, `--info-command`, `--spinner`, `--no-spinner`, `--separator`, `--no-separator`, `--ghost`, `--filepath-word`, `--input-border`, `--input-label`, `--input-label-pos` | checked | applied |
| Preview | `--preview`, `--preview-window`, `--preview-border`, `--preview-label`, `--preview-label-pos`, `--preview-wrap-sign` | checked | applied: the command's output is shown beside the list |
| Header, footer | `--header`, `--header-first`, `--header-border`, `--header-lines-border`, `--header-label`, `--header-label-pos`, `--footer`, `--footer-border`, `--footer-label`, `--footer-label-pos` | checked | applied |
| Binding | `--bind` (a malformed binding is an exit-2 error) | checked; a `reload` bound to `start` gives the candidates | the keys and events run their actions |
| Advanced | `--with-shell`, `--listen`, `--listen-unsafe` | checked; `--with-shell` chooses the shell of a command that gives the candidates | `--with-shell` chooses the shell of every command the finder runs; `--listen` and `--listen-unsafe` are refused with exit 2 |
| Directory traversal | `--walker`, `--walker-root`, `--walker-skip` | as without `-f` | the directory walker lists the candidates when standard input is a terminal and `FZF_DEFAULT_COMMAND` is unset or empty |
| History | `--history`, `--history-size` | accepted; the file is not opened, where fzf opens it (see "Known gaps") | the file is created when missing, its queries can be stepped through, and a shown finder adds its query, unless empty, when it ends |
| Shell integration | `--bash`, `--zsh`, `--fish`, `--nushell` (print a script and exit 0; the same bytes on Windows and Linux, ADR-0158) | yes | print and exit |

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
| `FZF_DEFAULT_COMMAND` | The command fzf runs for candidates when standard input is a terminal, with and without `-f`. | yes |
| `FZF_API_KEY` | API key fzf's `--listen` server requires; unused by snip. | man page |
| `NO_COLOR` | Turns colours off (interactive display). | yes, on a pseudo-terminal |
| `SHELL` | Shell for `FZF_DEFAULT_COMMAND`, `--preview` and `execute` actions on Linux and macOS. | man page |

The finder, as fzf, exports `FZF_*` variables (`FZF_QUERY`, `FZF_LINES`, `FZF_PREVIEW_LINES` and others) to
the commands it runs. snip never sets `FZF_PORT` or `FZF_SOCK`.

## Interactive finder (ADR-0161)

Without `-f`, `snip fuzzy` draws the finder on the controlling terminal (`/dev/tty`, on Windows the
console), reads keys and the mouse from it, and prints the selection to standard output when it ends.
Candidates come from standard input when that is not a terminal, else from `FZF_DEFAULT_COMMAND`,
else from the directory walker; a `reload` bound to `start` replaces all three. It is built in these
libraries under `Original/Fzf/`, each with a `.UnitTests` twin and tested without a real terminal.

| Library | Does |
|---|---|
| `Snip.Fzf.Options` | Typed option values, those of the finder included: colours, borders, info, walker, preview window, sizes, bindings |
| `Snip.Fzf.Filter` | The ranking, shared by `-f` and the finder |
| `Snip.Fzf.Terminal` | The `IFzfTerminal` seam, screen frames, the input decoder, the `AnsiScreen` emulator, the frame writer, inline mode; connects the real terminals of `Shared/TerminalDevices` (ADR-0196) |
| `Snip.Fzf.Session` | Items, query editor, live matcher, cursor and marks |
| `Snip.Fzf.Process` | `IFzfProcessRunner`, shell choice and quoting, `FZF_*` variables, placeholders |
| `Snip.Fzf.Source` | Candidates from standard input, the directory walker, `FZF_DEFAULT_COMMAND` and `reload` |
| `Snip.Fzf.Render` | Theme, borders, layout, list, input, info, header, footer and preview painters: state to frame |
| `Snip.Fzf.Actions` | Keymap, events, mouse and the actions, one file each, their groups named by assembly attributes (ADR-0165) |
| `Snip.Fzf.Finder` | Event loop, exit codes, history, preview, `execute`, `become`, `reload`, run-time settings, suspend and signals |
| `Snip.Fzf.UnitLibrary` | Runs the finder when `-f` is absent; refuses `--listen` |

### What runs commands and writes files

- `--preview`, `execute`, `execute-silent`, `become`, `reload`, the `transform` actions and
  `FZF_DEFAULT_COMMAND` run through `IFzfProcessRunner`. `become` runs its command as a child and the
  finder exits with its code, where fzf on Linux and macOS replaces its own process (ADR-0177).
- `--history` writes its file, and a `{f}` placeholder writes a temporary file.
- The console and the .NET API allow these. Through the MCP server none is allowed (ADR-0213): no
  call writes a file, starts a program or opens a terminal, and `FZF_DEFAULT_OPTS`, `FZF_DEFAULT_OPTS_FILE`
  and `FZF_DEFAULT_COMMAND` are not read (ADR-0440). The tool's description says that
  `--history` and bindings that run a command are refused. A run that reaches a command, or has to
  write a history file, exits 2 and says so on standard error.

### Without a terminal

A run with no terminal exits 2 with `inappropriate ioctl for device` on standard error, on Windows
`The handle is invalid.` (ADR-0161), unless `-1` or `-0` settles the outcome first. The .NET API and
the MCP server give the run a text as standard input, so a finder that has to show itself always gets
this answer there. macOS was not measured; snip
gives it Linux's text.

## Interactive measurements

### Method

`Conformance/Fzf/Snip.Conformance.Fzf.IntegrationTests/Interactive` runs the pinned fzf 0.76.0 and
`snip fuzzy` in turn on the same candidates and keys (`PtyDriver` in
`Conformance/Harness/Snip.Conformance.PseudoTerminal.IntegrationTests`), on Linux only:

- Each runs under util-linux's `script` after `stty rows R cols C -onlcr echo`, mostly 80 by 24
  (some cases 40 by 10), with `TERM=xterm-256color`, `SHELL=/bin/sh` and no `FZF_DEFAULT_OPTS`.
  Candidates come from a file on standard input and standard output goes to a file, so the terminal
  carries only the screen and standard error.
- The harness answers the cursor position request (`ESC[6n`) and sends each key once the screen
  shows what the key before it leads to, not after a fixed wait.
- It compares the exit code, the bytes of standard output and the screens (the last one and the one
  left behind), cell by cell with colours and attributes. Raw terminal bytes are never compared: they
  depend on timing.
- Elsewhere than on Linux, or with `SNIP_UPSTREAM_FZF` unset, the tests end Inconclusive.

All 201 tests of the project, the `-f` differential tests included, passed on Linux in CI on
2026-12-22 (run 51245945509, commit 43dfd3e4). `--listen` is the one case there that expects a
difference.

By hand, fzf was measured with fixed waits under `script` in WSL. On 2026-12-18, a three-line input
at 40 by 10: fzf enters the alternate screen (`ESC[?1049h`), turns on synchronized output
(`ESC[?2026h`) and sends `ESC[6n` before it draws, redraws as cell diffs, and on Enter leaves the
alternate screen and writes the selection to standard output (exit 0).

### Measured frames and outcomes

The candidates are the five lines of "Measurements" unless stated; rows and columns count from 0.

| Case | fzf 0.76.0, and compared with snip |
|---|---|
| First screen, `R` rows | Prompt `>` on the last row, the count `5/5` on the row above, the list upwards: `▌ src/main.rs` on row `R-3`, `▌ Main.go` on row `R-7` |
| Colours, 256-colour default | Current line on ANSI background 236; matched characters ANSI 108, on the current line 151 |
| Input not yet ended | A braille spinner in the first column of the info line |
| Enter; Enter with no match | Prints the current line, exit 0; prints nothing, exit 1 |
| Esc or Ctrl-C | Prints nothing, exit 130 |
| `-1` or `-0` settled by `-q` | No screen is drawn; exit 0 with the line, or exit 1 |
| `--print-query`, `--expect=ctrl-a` | The query, or the key (an empty line for Enter), comes before the selection |
| `--layout=reverse`, `reverse-list` | Prompt on row 0; or the list from row 0 with the prompt on the last row |
| `--height=...` | Draws below the cursor without the alternate screen; on exit the finder is erased |
| `--preview 'echo preview of {}'`, 80 by 24 | The text starts at row 1, column 42 (`right`); row 13, column 2 (`down`); row 1, column 2 (`up` and `left`) |
| Preview position counter | A command that ends soon after its output shows none. One that outlives its output long enough for it to be drawn (from about 200 ms) leaves `1/N`: fzf draws the unchanged output again and counts all but its first line as out of view. snip does the same |
| Slow preview, cursor moved | The first command is killed and the next line's preview shown |
| `--bind=enter:become(echo became {}; exit 7)` | Prints `became src/main.rs`, exit 7 |
| `--history`, two runs that each enter `main` | The file holds `main` twice; `ctrl-p` in the second run brings the query back |
| No controlling terminal (`setsid`) | Exit 2, `inappropriate ioctl for device` |

The tests also compare layout options (borders and labels, margin, padding, info styles, prompt,
ghost, pointer, marker, header, footer, the `--style` presets, colour schemes and `NO_COLOR`, long and wide
candidates, gaps, scrollbar, resizing), multi-select, `--tac`, `--no-sort`, `--read0`, `--ansi`, the
other preview window cases, `toggle-preview` and preview scrolling, the bindings `select-all`,
`change:first`, `start:reload`, `execute`, `execute-silent`, `transform-prompt`, `change-prompt`,
`unbind` and `rebind`, and the `FZF_*`, `LINES` and `COLUMNS` variables a preview sees (without
`FZF_IDLE_TIME`, which depends on the machine's speed). What these cases run matched; an option or
action they do not run has not been compared on a pseudo-terminal by them.

## Differences from fzf

### Recorded in `KnownDifferences.txt`

The entries for `fuzzy` in `Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt`:

| Difference | Reason |
|---|---|
| `--listen` and `--listen-unsafe` without `-f`: fzf opens an HTTP server and shows the finder; snip exits 2 and writes `snip fuzzy does not support --listen or --listen-unsafe: snip never opens a network port` to standard error. A later `--no-listen` takes the option back. `--help` is fzf's text with one line added that says so. | Snip never opens a network port; a script that waits on the port would hang if the option were ignored (ADR-0161) |
| On Linux and macOS, piped to a program that stops reading (`\| head -1`), snip exits 0 where SIGPIPE ends fzf, which a shell reports as 141. | ADR-0192; BL-558 is to close it |

### Kept by decision, outside that file

- `become` is a child of the finder, which keeps its own process ID (ADR-0177).
- A `reload` command still running is killed before a `become` command starts; fzf leaves it running
  (ADR-0177).
- On Windows, a preview whose cancelled `cmd` or `powershell` command left a program holding its output shows the next
  preview at once, where fzf shows none until that program ends.
- Two Windows command-line differences are listed in `Snip.Fzf.Process.UnitLibrary/CLAUDE.md`.

- A terminal's bracketed paste mode report that is broken off or never ends is dropped; fzf types it into the
  query. On Windows a finder that ends or runs a command leaves the mode on when the terminal reported it on; fzf turns it off
  (ADR-0231).
- Results of an older search do not end `wait` or the wait for a tracked item, nor raise `load`, `zero`, `one` or `result-final`; in fzf
  they can, depending on timing (ADR-0325).

### Known gaps

Open on the board on 2026-12-22; some were read in fzf's source and not yet measured.

| Gap | Task |
|---|---|
| A preview or `--ansi` line draws every underline style plain, and drops underline colours and links | BL-442 |
| `--color=header:strip` and `strip` on the footer, prompt and labels keep the text's own colours | BL-713 |
| An accented letter in the query does not find the same letter written with a combining mark | BL-894 |
| A link one line leaves open is not carried into the next line under `--ansi` | BL-896 |
| Without a scrollbar, the space left of the right border keeps the border's colour | BL-699 |
| Inline header and footer sections have no separator, label or side colours | BL-433 |
| Tabs and `--no-color` in `--border-label` and `--list-label` | BL-592 |
| The separator with `--preview-window=next` and a preview only a binding shows | BL-497 |
| The query is not cut at 1,000 runes | BL-413 |
| A long search shows no percentage | BL-463 |
| `trigger` lists that end the finder, and `bg-transform` output events | BL-431 |
| `focus` after a reload with `--id-nth` | BL-462 |
| The paste mode query is sent to Apple's Terminal.app too, where fzf leaves it out | BL-638 |
| `--history` under `-f`, and the order and wording of its errors | BL-471 |
| `--no-listen-unsafe` is refused as unknown | BL-524 |
| Some combined option checks | BL-303 |

`--man` and the shell integration scripts print fzf's texts (ADR-0155, ADR-0158); the scripts call
`fzf`, not `snip fuzzy`.
