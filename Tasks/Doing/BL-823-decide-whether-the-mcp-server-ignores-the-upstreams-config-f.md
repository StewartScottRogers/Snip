---
id: BL-823
title: Decide whether the MCP server ignores the upstreams' config files and apply it
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Hosts/Mcp/Snip.Mcp.UnitLibrary, Hosts/Mcp/Snip.Mcp.UnitTests, Hosts/Mcp/Snip.Mcp/README.md]
requirement: none
created: 2026-12-23
completed:
---
# BL-823 — Decide whether the MCP server ignores the upstreams' config files and apply it

## Goal

It is decided, and true of the code, whether a call through the MCP server takes options from the upstreams' config files and option variables.

## Context

Found by BL-647. Measured in a Linux container on 2026-12-23: a config file for every user (/etc/bat/config) or the user's own changes what `snip_view` returns. With `--paging=always` in it every call ends with exit 2 (the gate refuses the pager, nothing starts), with `--bogus` every call ends with exit 2, and with `--decorations=always --style=numbers` every result gains line numbers. An agent cannot see why, and has to pass `--no-config` itself. For ignoring them: a call then means the same on every computer, and a file another user can write does not steer an agent's tools. Against: ADR-0002 (upstream-exact options), and a user may want their settings there. The same holds for ripgrep's RIPGREP_CONFIG_PATH, fzf's FZF_DEFAULT_OPTS, gdu's gdu.yaml and Miller's .mlrrc. Hosts/Mcp/Snip.Mcp/README.md says that config files cannot make a call act (ADR-0213); that stays true either way.

## Acceptance criteria

- [ ] An ADR records the decision, for all the upstreams that read a config file or an option variable, and why.
- [ ] Hosts/Mcp/Snip.Mcp/README.md says whether a call reads them.
- [ ] If they are ignored, unit tests pin that `snip_view` returns the same with and without a config file; if not, that a refused call names what refused it.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the changed libraries.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-25: Backlog -> Doing. Criteria at claim: 50c1034b 25a0ecdf e8c69e0e 8374a2f7.
