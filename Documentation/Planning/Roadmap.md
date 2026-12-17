# Roadmap

## Milestone 1 - Vertical slice: `snip find` (ADR-0005)

1. Intake: confirm fd's licence and pin its behaviour (ADR-0003).
2. Shared layers: `Snip.Globset`, `Snip.Ignore`, `Snip.Walk`, `Snip.Output`.
3. fd parts: Options, Filters, Exec, Output; then `Snip.Fd` wires them.
4. Differential harness: run `snip find` and pinned fd on the same fixture tree.
5. Hosts: `snip --ai-help`, `Snip.Api` documented, `snip-mcp` with MCP over stdio and a `find` tool.
6. First verified Snippy cookbook recipe.

## Milestone 2 - Fan out to all nine remaining upstreams at once

One intake task per upstream, then every part library in parallel: ripgrep, fzf, duff, gdu, eza,
bat, csvkit, jq, Miller. Each upstream's lanes stay inside `Original/<Upstream>/` (ADR-0004).

## Milestone 3 - Releases and cookbook

Numbered releases to nuget.org (`Snippy.Snip`, `Snippy.Snip.Api`, `Snippy.Snip.Mcp`, `Snippy.<Upstream>`),
and the Snippy cookbook gated on every recipe running against the release.
