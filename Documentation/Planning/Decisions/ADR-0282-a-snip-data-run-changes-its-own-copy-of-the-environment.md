# ADR-0282: A snip data run changes its own copy of the environment

- Status: Accepted
- Date: 2026-12-23
- Decided by Claude under Stewart's delegation (BL-691)

## Context

mlr's `ENV["X"] = "y"`, `unset ENV["X"]` and `--tz` change the variables of mlr's own process, which ends with the run. `snip data`
did the same, but `Snip.Api` and `snip-mcp` run many commands in one process, and `snip-mcp` runs several at once. Measured on
2026-12-23 through both: after one run assigned them, later runs saw `MLR_NO_SHELL`, `TZ`, `PATH`, `JQ_COLORS` and
`RIPGREP_CONFIG_PATH`, in `snip data` and in `snip json` and `snip search`. So a program could lift `MLR_NO_SHELL`
for every later run, or give another command a configuration file.

What mlr 6.24.0 does within a run, measured on Windows the same day:

| Program | mlr |
|---|---|
| `ENV["X"]="q"`, then `system`, `exec` or a command redirect | the command sees `q` |
| `ENV["PATH"]="<folder>"`, then `exec("tool")` | `tool.exe` or `tool.bat` of that folder runs, by the `PATHEXT` the program may have changed; nothing else is found |
| `exec("tool")` with `tool.exe` only in the current directory, or `PATH` set to `.` | `(error)` |
| `ENV["a=b"]="c"` | exit 1, `mlr: setenv: The parameter is incorrect.` |
| a value or name with a NUL | exit 1, `mlr: setenv: invalid argument` |
| `unset ENV["a=b"]` | nothing happens |

## Decision

- **Each run copies the process's variables when it starts** (`MillerRunEnvironment`) and never writes to the process. The main
  flags, the `.mlrrc` lookup, `ENV`, `--tz` and the time functions use the copy, and every program the run starts gets it. The
  console, the API and the MCP server share this one path.
- **`exec` finds its program in the copy's `PATH`** (`MillerProgramSearch`, after Go's `exec.LookPath`), because the operating
  system and .NET search the process's, and other directories, the current one included, before it. When they would find the same
  file by its name, the program is started by its name, so it sees the name as `$0`, as with mlr.
- **A variable the operating system would refuse stops the run with mlr's message**, since no system call refuses it now. For `=` in a name
  outside Windows that is `mlr: setenv: invalid argument`, exit 1, measured with mlr 6.24.0 on Linux.

Rejected: putting the variables back after each run. Runs at the same time would still see each other's values, and so would
the host application.

## Consequences

- A host application no longer gets a variable that a DSL program assigned. That was never described as working.
- A change the host makes to its variables during a run is not seen by that run.
- On Windows `exec` now runs `.bat` and `.cmd` files by name and refuses a program from the current directory, as mlr does.
- Otherwise, as when the run changed `PATH`, a program sees its full path as `$0`, where mlr gives it the name: .NET cannot start one
  file under another name.
