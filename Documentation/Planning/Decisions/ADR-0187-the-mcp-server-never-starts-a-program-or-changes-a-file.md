# ADR-0187 — The MCP server never starts a program or changes a file

- **Status:** Accepted
- **Date:** 2026-12-22
- **Decided by:** Claude under Stewart's delegation (BL-501)
- **Extends:** ADR-0183, which refused changes to database files only

## Context

The MCP server runs the same commands as the console, and several of them can start any program or overwrite any file. A call is
written by a model, often from text it has read, and tools named `snip_find` or `snip_data` do not look as if they could do
either. The person who set the server up has not chosen that. Options also come from places a call does not show:
`RIPGREP_CONFIG_PATH`, `FZF_DEFAULT_OPTS`, `.mlrrc`.

## Decision

**Through the MCP server no command starts a program, and none creates, changes or deletes a file.** There is no way to switch
this off: whoever wants it runs `snip` in a shell, under that shell's own permissions. If a switch is ever added, it is set by
whoever starts the server, never by a tool call. The console and the .NET API keep their full behaviour.

| Command | What could run or write | Through MCP |
| --- | --- | --- |
| `find` | `-x`, `-X` run programs | Refused |
| `search` | `--pre` and `-z` run programs, also from the `RIPGREP_CONFIG_PATH` file | Refused. `-z` on a file that needs no program works |
| `fuzzy` | The finder's preview, `execute`, `become`, `reload`, `transform` and `FZF_DEFAULT_COMMAND` run programs; `--history` and the `{f}` temporary files are written | Refused. `snip fuzzy` does not reach the finder yet (BL-383); `-f` needs none of it |
| `disk` | `-o` with a file name writes it, after a probe file beside it | Refused. `-o -` works |
| `csv` | `in2csv --write-sheets` writes files; csvsql and sql2csv write databases | Refused; databases as ADR-0183 says, with SQLite's message and exit 1 |
| `data` | The DSL's `system`, `exec` and `\|` redirects run programs; `>` and `>>` redirects write files | Refused |
| `duplicates`, `list`, `view`, `json` | Nothing: they only read, and bat's pager is not ported | - |

Options not ported yet (`rg --hostname-bin`; `mlr -I`, `--prepipe`, `split`, `tee`, `case`; `gdu --write-config`; bat's pager) answer "not yet
ported". Once ported they are refused too, because of how this is enforced:

- **One gate.** `SideEffectGate` in the new shared library `Snip.SideEffects` is where every port starts a program or opens a
  file for writing. `snip-mcp` closes it before its first call and nothing can open it again. The arguments are not looked at.
- **It belongs to the process, not to the call.** The rules here prefer an injected seam, but a setting passed from hand to
  hand can be forgotten by a new port, which would then be allowed. A closed process cannot be forgotten.
- **A test fails when code goes round it.** `SideEffectRoutesTests` reads the compiled code of every library the catalogue
  uses. A type that can write or run, such as `File` or `Process`, is closed except for members known only to read, and every
  imported native function must be on its list with a reason.
- **A refusal is always reported.** It is an exception no port catches. The host also keeps its own list of each call's
  refusals, so a command that swallows one is still reported. The answer is a message on standard error, exit code 2 (1 means
  "nothing matched" to rg and fzf), no standard output, and `isError`.

## Consequences

- A configuration file that names a preprocessor makes every `snip_search` call that would use it fail; `--no-config` avoids it.
- The gate confines writing and running only. A call can still read every file the user can read.
- The test sees .NET calls and native imports. It does not see reflection.
- `Snip.Fzf.Process` was held by another task, so its two places still start programs and write temporary files directly, and
  they are on the test's list. The finder reaches them only through `FzfGatedProcesses` and `FzfGatedTemporaryFiles`, which ask
  the gate first, so no route is open. BL-508 moves the gate into them.
- `snip data`'s `ENV` assignments change the server's own environment, which later calls read. That can run or write nothing,
  but it leaks between calls; BL-509 fixes it.
