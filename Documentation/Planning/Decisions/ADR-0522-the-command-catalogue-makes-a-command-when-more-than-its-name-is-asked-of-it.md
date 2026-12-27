# ADR-0522: The command catalogue makes a command when more than its name is asked of it

- **Status:** Accepted
- **Date:** 2026-12-27
- **Decided by:** Claude under Stewart's delegation (BL-879)
- **Changes:** how a command is registered in `CommandCatalogue` (ADR-0004); `ISnipCommand` is unchanged

## Context

`CommandCatalogue.All` made every command, so each run of a managed snip loaded the libraries of all ten ports, although it runs one. When the
content of the libraries is new to a computer, loading them is slow (tens of seconds were measured on Windows in BL-868).

## Decision

Each entry of `All` is a `DeferredSnipCommand`: it holds the command's name and a function that makes the command. The name is given without
making it. Every other member makes it, once. Finding a command by name (`SnipCli`, `SnipClient`, the refusal of unreadable names) therefore
loads no port, and running it loads that port alone. No reflection is used, so trimming and Native AOT are unaffected.

`snip --help`, `snip --ai-help all` and the MCP server's list of tools ask every command for its summary or help, and load all ten as before.

## Consequences

- A registration line names the command twice: `new DeferredSnipCommand("find", () => new FdCommand())`. A test compares the two names.
- A port's type named outside its function, as `command is CsvkitCommand` was, loads that port in every run.
- The native snip of the releases is one file; this changes little there.
