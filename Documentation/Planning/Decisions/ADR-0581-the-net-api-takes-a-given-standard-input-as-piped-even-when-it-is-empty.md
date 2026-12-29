# ADR-0581 — The .NET API takes a given standard input as piped, even when it is empty

- **Status:** Accepted
- **Date:** 2026-12-29
- **Decided by:** Claude under Stewart's delegation (BL-1017)

## Context

Snippy reported that with `Snippy.Snip.Api` 0.1.0-preview.6, `RunAsync(["search", "TODO"], "")` searches the working folder,
where empty input piped into `snip search TODO` is searched and ends with exit code 1. A program whose text happens to be empty
so searched files it did not mean to. `""` was also the parameter's default, so the API could not tell "no standard input" from
"an empty one", and `RunAsync(args, null)` threw `ArgumentNullException`.

`search` is the one command that chooses what to read by whether standard input holds anything. It asks a text reader whether it
has a character, which an empty text has not.

## Decision

- `RunAsync`'s `standardInput` is `string?`, and its default is `null`.
- `null`, given or omitted, is no standard input: the command gets an empty `StringReader`, as before.
- A text, `""` included, is piped input: the command gets a `PipedTextReader`, a `StringReader` in
  `Snip.Command.Abstractions` that `search` takes as readable even when it is empty.
- The MCP server is not changed here. A call that leaves `standardInput` out must go on searching the folder; a call that gives
  `""` still does too, which is a task of its own.

## Why

- A caller that passes a variable gets the command line's answer for the same text, and never more files read than there.
- A caller that omits the argument keeps what it had, so `["search", "TODO"]` still searches the folder.
- The type says which of the two a host means, where the text alone cannot. The console's `StreamReader` is asked about the
  process's own input as before.

## Consequences

- Source that compiled before compiles unchanged.
- A caller that passed `""` to mean none now has its `search` without a path read the empty input. So does code compiled against
  0.1.0-preview.6 or earlier that omitted the argument, until it is compiled again: C# writes the default into the call.
- `list` without a file reads names from standard input, and none is given, so it lists nothing through the API, where at a
  terminal it lists the working folder. That is unchanged here.
