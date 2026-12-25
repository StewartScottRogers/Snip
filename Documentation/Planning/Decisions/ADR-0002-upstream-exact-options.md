# ADR-0002 — Each subcommand takes its upstream's exact options and output

- **Status:** Accepted; amended by ADR-0440 (a call through the MCP server takes options from its arguments alone)
- **Date:** 2026-12-16
- **Decided by:** Claude under Stewart's delegation (recommended and approved at setup)

## Context

`snip find`, `snip search` and the rest could either invent one consistent Snip option style or
take each upstream's own options. Curl is a drop-in replacement for curl and is tested byte for byte
against it; that differential testing is what makes its compatibility claims checkable.

## Decision

Each subcommand accepts its upstream's own options and produces its upstream's standard output,
standard error and exit codes: `snip find -e json` behaves as `fd -e json` and `snip json '.a'` as
`jq '.a'`. Snip's own options are only `snip --help`, `snip --version` and `snip --ai-help`.
The oracle is the release pinned in `UpstreamVersions.json`. Additions beyond the upstream (such as
structured JSON output where the upstream has none) are extensions and are documented as such.

## Consequences

Good: every compatibility claim is checked by a differential test; people who know fd, rg or jq
already know Snip; the cookbook can say exactly which upstream behaviour a recipe relies on.
Bad: option styles differ between subcommands, as they differ between the upstreams.
