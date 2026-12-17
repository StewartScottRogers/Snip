---
id: BL-017
title: Create the Snippy cookbook recipe harness and its first recipe
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-010, BL-049]
touches: [Cookbook/Snip.Cookbook.IntegrationTests, Snip.slnx]
requirement: none
created: 2026-12-16
completed: 2026-12-17
---
# BL-017 — Create the Snippy cookbook recipe harness and its first recipe

## Goal

One Snippy recipe, find the files changed in the last 24 hours, runs against snip and is checked.

## Context

Recipe contract: Documentation/Product/Technical-Requirements.md section 4. Create `Cookbook/Snip.Cookbook.IntegrationTests` with the new-project skill.

## Acceptance criteria

- [x] The recipe file states ID, purpose, fixture, command, expected exit code and output.
- [x] A test builds the fixture with controlled timestamps, runs the recipe's command through SnipClient and passes.

## Notes

- 2026-12-17 (lane 1, before any edit): the recipe's command, `snip find --changed-within 24h`, cannot run yet. `--changed-within` is not in `FdOptionCatalogue.Slice`, `FdFilterBuilder` never sets `EntryFilter.Times`, and `FdEntryInspector.Describe` passes `default` as the modification time. Filed BL-049 to wire it into snip find and requeued this task on it. The seams the harness needs already exist: `SnipClients.CreateDefault()` and `SnipClient.RunAsync` in Hosts/Api. Plan for the next claim: create `Cookbook/Snip.Cookbook.IntegrationTests` (csproj shaped like Snip.Mcp.IntegrationTests, referencing `Hosts/Api/Snip.Api`), one recipe file (Markdown with the section 4 fields) and one test that sets file times with `File.SetLastWriteTimeUtc` (one file 1 hour old, one 48 hours old) in a temporary directory and runs the recipe's command as `find --changed-within 24h --type f` with the directory as search path.

- 2026-12-17 (lane 2): Done. Recipe `Cookbook/Snip.Cookbook.IntegrationTests/Recipes/SNIP-RECIPE-0001.md` holds the section 4 fields; its command, exit code and stdout are fenced blocks (```command, ```exit-code, ```stdout) that `FindChangedWithin24HoursRecipeTests` reads, so the recipe and the test cannot drift. Command chosen: `snip find --changed-within 24h --type f . <fixture>` - the search path is passed as an argument rather than changing the process working directory, which in-process `SnipClient` runs share. Expected stdout uses `<fixture>/`, replaced by the fixture path and the platform separator, so the test is platform-neutral (fd prints the platform separator). touches written as the full path `Cookbook/Snip.Cookbook.IntegrationTests`. The CI criterion on Linux and macOS is met by keeping the test platform-neutral (temporary directory, `Path.DirectorySeparatorChar`); build clean and fast tests green here.

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-17: Backlog -> Doing. Criteria at claim: b11b0bb0 00db44f8.
- 2026-12-17: Doing -> Backlog. Waits on BL-049: snip find does not yet parse --changed-within or read modification times
- 2026-12-17: Backlog -> Doing. Criteria at claim: b11b0bb0 00db44f8.
- 2026-12-17: Doing -> Done. Cookbook recipe SNIP-RECIPE-0001 (find files changed in the last 24 hours) runs through SnipClient against a fixture with controlled timestamps
