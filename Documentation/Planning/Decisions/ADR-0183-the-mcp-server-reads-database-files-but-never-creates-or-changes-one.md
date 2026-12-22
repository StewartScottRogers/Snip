# ADR-0183 — The MCP server reads database files but never creates or changes one

- **Status:** Accepted
- **Date:** 2026-12-22
- **Decided by:** Claude under Stewart's delegation (BL-335)

## Context

BL-335 switches on csvsql, which creates and changes sqlite files, and sql2csv, whose CREATE and DROP stay in the file. The
console, the .NET API and the MCP server all run the same commands. No decision said what the MCP server may write: ADR-0007
maps calls to commands and refuses none, ADR-0030 lets `snip find -x` run through every host, and the server's README says it
does not confine which files a command can reach. An MCP call is written by an agent, often from text it has read, and a
database can hold data that has no copy. `--overwrite` can lose rows even when the run fails (ADR-0171).

## Decision

- **Through the MCP server, csvsql and sql2csv read database files and never create or change one.** A run that would ends in
  `attempt to write a readonly database: ...` and exit 1, with the file byte for byte as it was. Databases in memory are not
  limited, so `csvsql --query` on CSV files works.
- **The refusal is in the file store**, `ReadOnlySqliteFileStore`, not in a check of the arguments: argparse takes shortened
  option names, Windows expands arguments, and SQL can write in many ways, but every write goes through the store.
- **The tool's description says so**: it is the command's `Summary`, which `tools/list` returns.
- `CommandCatalogue.AllWithReadOnlyDatabaseFiles` is what the MCP server serves. **The console and the .NET API write**: there
  the user, or the program's author, chose the command.

## Consequences

- An agent that must load a database runs `snip csv csvsql` in a shell, under that shell's own permissions.
- `sql2csv` or `csvsql --db` on a file that does not exist is refused, where csvkit creates it.
- Other commands still write or run programs through the MCP server: `snip find -x`, `snip disk -o`, `snip csv in2csv
  --write-sheets` and `snip data`'s output redirects and `system`. This decision does not change them; BL-501 asks what they
  should do.
