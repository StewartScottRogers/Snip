# ADR-0386 — snip --ai-help promises only what a command takes, and a test runs every promise

- **Status:** Accepted
- **Date:** 2026-12-24
- **Decided by:** Claude under Stewart's delegation (BL-902)

## Context

`snip --ai-help output` said that `--output text|json` chooses the form of every command's output (ADR-0021, ADR-0023). No command
ever took it: each refused it with its upstream's usage error. The option would have been Snip's own, and Snip's own options are
only `--help`, `--version` and `--ai-help` (ADR-0002). Nothing checked the help texts against the commands.

## Decision

- **The help changes, not the commands.** There is no `--output text|json`. The `output` category names what each command writes for a
  program that reads it, through its upstream's own options, and says that `snip list` and `snip view` have text only.
- `OutputFormat`, `OutputFormatOption` and `JsonLineWriter` are removed from `Snip.Output`: only their own tests used them. They were
  public, and `Snippy.Snip.Api` carries the assembly, but nothing in that package took or returned them, no document named them for
  its users, and only previews of 0.1.0 have been released.
- **A test runs every promise.** `AiHelpPromisesTests` in `Snip.Console.UnitTests` reads the category list and every category, and runs
  each command line and option they name against the real commands, in an empty directory and behind `SideEffectGate`, as the MCP server
  does. An option is tried alone and with a value, and each value of a list such as `auto|always|never` by itself.
- **Refused** means that standard error calls the option, the listed value or the subcommand unknown, in the words of that upstream's
  parser, or says that it is not yet ported or not supported. Another error, such as a missing file, is not a refusal. A second test
  gives every command, and every part with options of its own, an option that none has, so that no parser's words go unknown.
- **What a text says is refused must be refused**, so an option that is ported later cannot stay listed as missing.
- The texts have a form for this:
  - A code span that starts with `snip` is a command line, and one that starts with a dash is an option with its value. Nothing else
    may look so: write each option in full, never only its ending or a `*`.
  - `<name>` or a word in capitals stands for a value, `a|b` lists literal values, and `[...]` may be left out.
  - A sentence that starts with "Not yet ported" or "Not supported" names only what is refused, each as a command line that is
    refused as written. A block that says "Linux and macOS only" may name options that Windows refuses.
  - An item that starts with a tool's or verb's name in a code span gives that tool's options. Other options of `snip csv` belong to at
    least one of its tools.

## Consequences

A help text that names an option the command does not take fails the fast tests of the task that writes it. The test does not check what
an option does, nor what is refused only at a terminal. A requirement for structured output is met by the upstreams' own options.
