# Snip.Cli.UnitLibrary

The top of the snip command line: --help, --version, --ai-help and dispatch of a subcommand to its ISnipCommand.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Rules

- Snip.Console.UnitTests runs every command line and option that a help text names (ADR-0386), so a text says only what is taken,
  in the form that ADR gives, and what is refused in a sentence that starts with "Not yet ported" or "Not supported".
