# ADR-0399: The snip executable expands wildcards in snip data's arguments on Windows

- **Status:** Accepted
- **Date:** 2026-12-24
- **Decided by:** Claude under Stewart's delegation (BL-758)

## Context

`cmd.exe` and PowerShell pass `*.csv` on as it is. mlr.exe 6.24.0 expands it itself (`pkg/platform/getargs_windows.go`), unless `MSYSTEM` holds
text, as in an MSYS2 or Git Bash shell, which has expanded it already. `snip data` did not, so `snip data --icsv cat *.csv` failed where mlr
works. mlr does this to every argument, not only file names: `--ifs *` takes a file name as the separator, and a match that starts with a dash
is read as an option. It also joins `'$y = 1'`, which `cmd.exe` leaves in three pieces, and takes the text from the raw command line.

## Decision

1. **The same as mlr, for every argument.** `MillerWindowsArguments` follows mlr's source and `GoGlob` and `GoFileNamePattern` follow Go's
   `filepath.Glob`. Choosing which arguments are file names would differ from mlr, and the caller has a way out that mlr has: `MSYSTEM`.
2. **Only for the snip executable.** The .NET API and the MCP server get arguments, not a command line. A run is the executable's when its
   standard output is the process's own (`MillerSystem.IsProcessOutput`), which is how `MLR_ALWAYS_COLOR` is decided too. That needs
   nothing new in `SnipInvocation`, a type every port shares.
3. **Before anything reads the arguments,** and once: `-I` rewrites exactly the files that matched before the first one was changed.
4. **The raw command line comes from `GetCommandLineW`,** because .NET's `Environment.CommandLine` is put together again from the arguments and
   has lost the quotes. The words before `snip data`'s own arguments are left out, and mlr's name stands in for them.

## Consequences

- Where mlr panics, because a part in single quotes has no counterpart among the words of the raw command line, snip writes the first line of
  the panic and ends with exit code 2 (ADR-0124).
- When the process has no standard output at all, as when a service starts it with none, nothing is expanded, and `*.csv` is reported as a
  file that cannot be opened. No file is changed then.
- A .NET program that runs `MillerCommand` itself and gives it `Console.Out` counts as the executable, as for `MLR_ALWAYS_COLOR`. `SnipClient` never does.
- Go and .NET split a command line differently at a doubled quote inside quotes: after `"a""b c"` Go is outside the quotes and .NET inside. This is
  older than this decision, holds for every command, and is left as it is.
