# ADR-0023: snip --ai-help lists categories and takes each command's text from its ISnipCommand

- Status: Accepted
- Date: 2026-12-16
- Decided by Claude under Stewart's delegation (BL-013)
- Amended by [ADR-0386](ADR-0386-snip-ai-help-promises-only-what-a-command-takes-and-a-test-runs-every-promise.md): there is no `--output text|json`. The `output` category
  names what each command writes for a program that reads it.

## Context

`snip --ai-help` prints Markdown help an AI agent can act on, as `curl --ai-help` does. It
has no upstream to match: `--ai-help` is one of Snip's own three options (ADR-0002). It must
say which commands are ported, and a port must never edit Snip.Cli to add its own help.

## Decision

- `snip --ai-help` with no argument lists the categories: one per command (its name, summary,
  upstream and "ported" or "not yet ported"), then `exit-codes` and `output`.
- `snip --ai-help all` prints every section: each command, then Snip's own exit codes, then
  the `--output text|json` contract. `snip --ai-help <category>` prints that one section.
- A command's section shows its summary, upstream, status, the exit code 2 rule while it is
  not yet ported, and its own `ISnipCommand.AiHelp` text when it has any. Status and text are
  read through `ISnipCommand.IsPorted` and `ISnipCommand.AiHelp`.
- An unknown category, or more than one, is a usage error: exit 2, a message on standard
  error, nothing on standard output.
- `AiHelpWriter` in Snip.Cli.UnitLibrary writes it; `SnipCli.Run` dispatches `--ai-help` to it
  and `snip --help` lists the option.

## Consequences

A port adds its options and examples by overriding `AiHelp` and marks itself working by
overriding `IsPorted`; neither touches Snip.Cli. The Markdown is Snip's own and is pinned by
unit tests, not by a differential test.
