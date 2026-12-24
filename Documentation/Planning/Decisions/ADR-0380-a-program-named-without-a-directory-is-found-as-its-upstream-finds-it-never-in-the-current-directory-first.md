# ADR-0380: A program named without a directory is found as its upstream finds it, never in the current directory first

- Status: Accepted
- Date: 2026-12-24
- Decided by Claude under Stewart's delegation (BL-716)

## Context

`Process.Start` looks for a bare name in the program's own directory and the current directory before `PATH`: `CreateProcess` does on
Windows, .NET itself elsewhere, and there also for a relative path such as `./x`. So a file in a folder that a person only searches
could run. Measured on 2026-12-24 on Windows and Linux with a harmless marker program in each place, against the pinned releases and
with `NoDefaultCurrentDirectoryInExePath`, which some shells set and which hides the fault on Windows, left out:

| Command | snip ran from the current directory | The upstream |
|---|---|---|
| `find -x` | any bare name, on both systems, also over `PATH` and `System32` | fd runs none, unless `PATH` names the directory (`.`, an empty entry on Linux) |
| `view`'s pager | none | bat runs none, with the same exception |
| `fuzzy` on Windows | `cmd` for every command and the preview, the name in `SHELL` or `--with-shell`, `cygpath` | fzf refuses: `exec: "cmd": cannot run executable found relative to current directory` |
| `fuzzy` on Linux | `sh` for `become`, `execute`, `execute-silent` and `transform`; and `tput`, without being asked | fzf runs none, and refuses an empty or relative entry of `PATH` |
| `disk` | none | gdu refuses with fzf's words |

A second fault was found on the way. `snip find -x tool.bat` gave cmd.exe the file names unquoted, so a file named `a&b` ran `b`.
fd quotes them, and refuses a line break: `batch file arguments are invalid`.

## Decision

- **Each port finds the program itself, by its upstream's rules, and starts what it found.** Rust, as fd and bat use it, and Go, as
  fzf and gdu use it, have different rules, so a port keeps its own. `Shared/ProgramStart` holds what more than one port needs: the
  splitting of `PATH`, Go's search with its words, Rust's command line for batch files, and the choice of the name to start.
- **The name goes to .NET only when the operating system finds the same file by it**, as `MillerProgramSearch` does (ADR-0282).
  Otherwise the full path goes. .NET gives a program one text as both its path and its `argv[0]`, and the upstreams give the name.
- **Batch files run through the `cmd.exe` of the Windows directory**, never `COMSPEC` or a `cmd` found by name, with Rust's quoting.
- **`stty` and `tput`, which snip needs and the upstreams do not, come only from full paths in `PATH`.** No upstream says what to do
  there, so the strictest rule holds. When there is none, snip goes on as it does when they fail.
- **`SideEffectGate` is asked before every start**, as before (ADR-0213).

## Consequences

- A program sees its full path as `argv[0]`, where the upstream gives the name, when something else of that name would be found
  first, when its directory in `PATH` is quoted or relative, and for `my.tool` that is `my.tool.exe`.
- Between the search and the start, another process can still put a file of the name in the current directory. That needs a program
  that already runs as this user or may write there at that moment. Closing it takes a start that gives path and `argv[0]` apart.
- The Go refusal compares paths as text, as Go does with a relative one: a current directory that `PATH` names in full is allowed.
- `Z:tool`, a path relative to a drive's own directory, runs as bat's pager and is not found by snip. That is left as it is.
- `snip disk` now says that it `cannot run` a program from a relative directory of `PATH`, where ADR-0312 said it is not found.
- ripgrep's and Miller's ports have searches of their own, which this decision does not change.
