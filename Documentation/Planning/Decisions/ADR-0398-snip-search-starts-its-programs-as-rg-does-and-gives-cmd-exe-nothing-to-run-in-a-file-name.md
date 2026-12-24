# ADR-0398: snip search starts its programs as rg does, and gives cmd.exe nothing to run in a file name

- Status: Accepted
- Date: 2026-12-24
- Decided by Claude under Stewart's delegation (BL-919)

## Context

ADR-0380 left ripgrep's port out. Measured on 2026-12-24 against rg 16.0.0 with harmless programs of our own, without
`NoDefaultCurrentDirectoryInExePath`:

- On Windows a batch file given to `--pre` got file names that `cmd.exe` read: `d&ver&e.txt` ran `ver`, `c%OS%.txt` arrived as
  `cWindows_NT.txt` and `f^g.txt` as `fg.txt`. rg passes all of them on unchanged.
- On Linux the current directory's `gzip`, `hostname` or `--pre` program ran in place of the one in `PATH`, for `-z`, `--hostname-bin`
  and `--pre`. rg runs such a file only when `PATH` names that directory (`.`, or an empty entry) or the program is given with a directory.
- On Windows rg and snip both search only `PATH`; snip split a quoted entry at its `;`.

## Decision

- `RipgrepProcessStart` in `Snip.Ripgrep.Searcher` decides what is started, with `Shared/ProgramStart` as fd and bat do. It starts
  nothing, so its rules for both systems are unit-tested everywhere. `SystemChildProcessStarter` asks `SideEffectGate` first, as before.
- A batch file runs through the `cmd.exe` of the Windows directory with Rust's quoting, by its full path.
- **A batch file whose full path has a quotation mark, `^` or `%` is refused**, in rg's words. fd 10.5.2 starts such a file, so this rule
  is ripgrep's own and not in the shared library. It counts for the current directory's name too, when `PATH` names a relative directory.
- Off Windows the search is the C library's `execvp`: a file nobody may execute, or a directory, is passed over, and is the reason
  (`Permission denied (os error 13)`) when nothing else is found.

## Consequences

- As in ADR-0380, a program sees its full path as `argv[0]` when its name alone could find another file.
- A line break given to a batch file is refused with fd's words. No file on Windows can have one in its name, so rg's were not measured.
- A batch file given relative to a drive (`C:pre.bat`) while the current directory has a `%` in its name runs, where rg refuses it. Its
  path reaches `cmd.exe` without the `%`, so nothing in it is expanded.
