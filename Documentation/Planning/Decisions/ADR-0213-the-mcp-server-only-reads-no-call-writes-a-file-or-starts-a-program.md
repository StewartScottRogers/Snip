# ADR-0213 — The MCP server only reads: no call writes a file or starts a program

- **Status:** Accepted; amended by ADR-0353 (the server starts its own program once more for each call, and no other) and ADR-0440 (a call reads no configuration file or option variable of the upstreams)
- **Date:** 2026-12-22
- **Decided by:** Claude under Stewart's delegation (BL-501)

## Context

ADR-0183 stops csvsql and sql2csv changing database files through the MCP server and left the rest open. A call could still
run any program (`snip find -x`, `snip data`'s `system`) and write any file (`snip disk -o`, `--db` of ADR-0205). The upstreams'
options are meant for a person at a shell. An MCP call is written by an agent, often from text it has read, so a file that
says "run this" could reach a program with the user's rights. An MCP client asks the user about `snip_find`, a search tool,
not about the program inside its arguments. An agent that needs more usually has a shell tool with its own permissions.

## Decision

**A call through the MCP server may read files and compute. It may not create, change or delete a file, start a program or
open the terminal.** The console and the .NET API allow everything, as before: there the user, or the program's author, chose
the command.

| Command | What it could write or run | Through the MCP server |
|---|---|---|
| `snip find` | runs programs: `-x`, `-X` | refused |
| `snip search` | runs programs: `--pre`, `--hostname-bin`, and `-z`'s decompressors | refused |
| `snip fuzzy` | runs programs: bindings such as `start:reload`, `FZF_DEFAULT_COMMAND`; writes `--history` and `{f}` files | refused |
| `snip disk` | writes `-o FILE`, `--db FILE` (also `-r` on an empty file), `--log-file FILE` and `--write-config` (ADR-0279); deletes files and runs programs from its terminal UI | refused; `-o -`, `-l -` and reading a database with `-r` work |
| `snip view` | runs a pager, which `--help` does without being asked; writes its config file; deletes its cache files | `--paging=always` refused; `--help` is printed without a pager. `--generate-config-file` and `cache --clear` refused; `--diagnostic` leaves the pager's version out (ADR-0239) |
| `snip csv` | writes `in2csv --write-sheets` files; csvsql and sql2csv change database files | refused, the databases by ADR-0183's store |
| `snip data` | writes and runs through output redirects and pipes, `system` and `exec` | refused |
| `snip duplicates`, `snip list`, `snip json` | nothing | nothing to refuse |

- **All or nothing, with no list of harmless programs.** `-z` runs only decompressors the port names, but found on the PATH and
  fed a file the agent chose. One sentence that is always true is worth more to a client than that option.
- **The user's settings are no exception.** A `--pre` in ripgrep's configuration file or a pager in `BAT_PAGER` is refused too:
  the gate cannot tell where an option came from.
- **Refused at the last step before the operating system**, by `SideEffectGate` in the shared `Snip.SideEffects`, not by reading
  arguments: options can be shortened, come from files and variables, and hide in a program text. Each place that writes a
  file or starts a program asks the gate first.
- **The gate is ambient (an `AsyncLocal`), not a parameter.** A policy handed through ten ports' seams would be missed wherever
  one constructor builds the real thing by default, and missing it would allow. The scope follows the run into its threads and
  tasks, and two hosts in one process do not affect each other.
- **A refused run always says so and exits 2.** The gate keeps the first refusal, and `SideEffectRefusingCommand` writes
  `snip data: running '...' is not allowed here; the snip command line allows it` to standard error after the run, also where
  the port swallows the failure as its upstream does. The port's own message may come before it. The databases of ADR-0183 keep
  SQLite's message and exit 1.
- **Refused when it is reached, not when it is asked for**: `snip find -x` with no match is a normal run.
- **Three things are skipped without a refusal**, as the call did not ask for them: the pager of `snip view --help`;
  `tput colors`, which only finds how many colours a Unix terminal has; and the completion log file of `BASH_COMP_DEBUG_FILE`.
- **Each tool's description says it**, with the options refused: it is the command's `Summary`, which `tools/list` returns.
  `CommandCatalogue.AllWithoutSideEffects` is what the MCP server serves.

## Consequences

- An agent that must write or run something uses `snip` in a shell, under that shell's own permissions.
- `snip search -z` does not work through the MCP server.
- A port that adds a way to write a file or start a program must call the gate there; nothing checks that by itself.
  Miller's `tee` and `split` verbs, not yet ported, will be covered if they write through `IMillerFiles` and `IMillerProcesses`.
- Which files a call may **read** is still not limited: the server reads with the rights of the user who starts it.
