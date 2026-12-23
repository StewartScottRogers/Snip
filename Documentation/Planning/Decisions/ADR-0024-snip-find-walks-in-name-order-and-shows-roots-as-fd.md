# ADR-0024 — snip find walks one thread in name order and shows search roots as fd 10.5.2 does

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-010)

## Context

`FdCommand` wires fd's options, the shared walk, fd's filters and fd's result formatter. fd
walks in parallel, so the order of its results changes from run to run; scripts that need an
order sort them. `ISnipCommand.Run` is synchronous while `DirectoryWalker.WalkAsync` is
asynchronous. fd's display of a search root was measured with the pinned fd 10.5.2 on Windows:

| Command | fd prints |
|---|---|
| `fd one` | `a\one.cs` |
| `fd one .` and `fd one .\` | `./a\one.cs` (corrected on 2026-12-22, BL-427) |
| `fd -0 one` | `./a\one.cs` then NUL |
| `fd one ./a` | `./a\one.cs` |
| `fd one a/` | `a/one.cs` |
| `fd x nosuch` | `[fd error]: Search path "nosuch" is not a directory.`, `[fd error]: No valid search paths given.`, exit 1 |
| `fd cs a nosuch` | the first error line, then the results, exit 0 |

## Decision

- The walk uses `WalkOptions.NameOrder = StringComparer.Ordinal`: one thread, depth first, each
  directory's entries in ordinal name order. The set of results is fd's; their order is the same
  on every run, which tests and differential comparisons (which sort both outputs) rely on.
- `Run` waits on the walk with `GetAwaiter().GetResult()`. An ordered walk runs on its own
  thread pool task, so the wait cannot deadlock on a synchronisation context.
- The working directory, given as `.`, `./` or `.\` or as the default, walks as `./`, as in fd, whose
  errors always show it (`./s\locked`). Results lose the `./` only when no search path is given and
  neither `-0`, `-x` nor `-X` is (corrected on 2026-12-22, BL-427; it used to walk as an empty root).
  Every other path is joined on as given. With `-a` each root is made absolute through `FdAbsolutePath`.
- A path that is not a directory is reported with fd's text and left out; with none left the
  command exits 1. An invalid pattern exits 1 with `[fd error]: ` and .NET's message, which
  differs from Rust's regex text (a follow-up task).
- Walk problems are dropped unless `--show-errors` is given, and then written as fd words them, in the
  walk's order. Ignore-file problems are always dropped: fd shows them with no option. With `-L` a link
  whose target is missing is a result, not a problem, and every other link is judged by its target
  (BL-427).
- `.fdignore` is read beside `.gitignore` and `.ignore`; `-I` reads none of them.
- fd counts no file executable on Windows; elsewhere `-t x` reads the Unix execute bits.

## Consequences

`snip find` is slower than fd on large trees, since it walks on one thread. A parallel walk with
a sorted buffer can replace it later without changing any output.
