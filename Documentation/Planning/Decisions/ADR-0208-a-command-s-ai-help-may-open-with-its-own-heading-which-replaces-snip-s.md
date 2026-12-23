# ADR-0208: A command's AI help may open with its own heading, which replaces snip's

- Status: Accepted
- Date: 2026-12-22
- Decided by Claude under Stewart's delegation (BL-401)

## Context

ADR-0023 has `AiHelpWriter` write `## snip <name>`, the summary, the upstream and the status, then
the command's own `ISnipCommand.AiHelp`. All ten ported commands open that text with their own
heading, such as `## snip csv (csvkit 2.2.0)`, so each section had two. The command's heading says
which upstream release the port follows; the writer's does not.

## Decision

- When the first line of `AiHelp` is `## snip <name>`, alone or followed by a space and more text,
  `AiHelpWriter` writes that line as the section's heading in place of its own.
- Otherwise, as for a command not yet ported, the writer's `## snip <name>` is the heading.
- The summary, upstream and status follow the heading either way, then the rest of `AiHelp`.

## Consequences

Each command's section has one heading, and it keeps the upstream's version. No command's text
changes. `AiHelpHeadingTests` in Snip.Console.UnitTests checks every command in `CommandCatalogue`.
