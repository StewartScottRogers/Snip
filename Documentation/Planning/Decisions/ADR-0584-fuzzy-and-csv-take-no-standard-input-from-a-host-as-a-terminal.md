# ADR-0584 — fuzzy and csv take no standard input from a host as a terminal

- **Status:** Accepted
- **Date:** 2026-12-29
- **Decided by:** Claude under Stewart's delegation (BL-1020)

## Context

`snip fuzzy` takes its candidates from standard input when that is not a terminal, else from `FZF_DEFAULT_COMMAND`, else from
walking the working folder. The .NET API and the MCP server give `NoStandardInputReader` when their caller gives no standard
input (ADR-0583), which `fuzzy` did not look for: `fuzzy -f` matched nothing and ended with exit code 1, which reads as no
such file. The csvkit tools ask whether standard input is a terminal too, and answered a call with no file and no standard
input as for empty input: `csvstat` described an empty table in place of saying that it has none.

The other commands were checked. `search` (ADR-0581) and `list` (ADR-0583) already tell the two apart. `duplicates`, `json`,
`data` and `view` read standard input at a terminal too, where nothing typed is what a host's empty reader gives. `find` and
`disk` choose nothing by it.

## Decision

- `fuzzy` takes `NoStandardInputReader` as a terminal where nothing is typed: under `-f`, and in the finder where `-1` or `-0`
  settles the run, the candidates come from `FZF_DEFAULT_COMMAND` or the walker.
- The csvkit tools do the same: each answers as csvkit does at a terminal, most saying on standard error that there is no input.
- A given text, `""` included, is read as before.
- Through the MCP server `FZF_DEFAULT_COMMAND` is not read (ADR-0440) and no program starts (ADR-0213), so `fuzzy -f` walks.
  Through the .NET API, which reads the process's variables, it runs when set, as at a terminal.

## Why

One rule for what no standard input means, in every command that asks, so that no call reads as an empty answer.

## Consequences

- A .NET API caller that omits the argument for `fuzzy -f` now gets the working folder's files, or what
  `FZF_DEFAULT_COMMAND` prints when the process has it set, where it got nothing before.
- A csv call with no file and no standard input now reports that it has no input.
