# Roadmap

## Milestone 1 - Vertical slice: `snip find` (ADR-0005)

1. Intake: confirm fd's licence and pin its behaviour (ADR-0003).
2. Shared layers: `Snip.Globset`, `Snip.Ignore`, `Snip.Walk`, `Snip.Output`.
3. fd parts: Options, Filters, Exec, Output; then `Snip.Fd` wires them.
4. Differential harness: run `snip find` and pinned fd on the same fixture tree.
5. Hosts: `snip --ai-help`, `Snip.Api` documented, `snip-mcp` with MCP over stdio and a `find` tool.
6. First verified Snippy cookbook recipe.

**Done on 2026-12-17.** Every item above is in the repository: fd's licence recorded in
`Documentation/Product/Upstreams/Fd.md`; `Snip.Globset`, `Snip.Ignore`, `Snip.Walk` and
`Snip.Output`; fd's Options, Filters, Exec and Output parts wired by `Snip.Fd` and registered in
`CommandCatalogue.cs`; differential cases against pinned fd (BL-012); `snip --ai-help` (BL-013),
`snip-mcp` over stdio (BL-016); and recipe `SNIP-RECIPE-0001` (BL-017). Commit `a976e9c`
completed the last slice task. CI run
[50020207208](https://github.com/StewartScottRogers/Snip/actions/runs/50020207208) on its
descendant `0aeddf1` proved it: build and fast tests green on Windows, Linux and macOS, the
quality gates and the Snip.Mcp pack green on every platform. Its one red job, the macOS guard
hooks check, timed out after 54 minutes on the runner; no slice code runs in that job.

## Milestone 2 - Fan out to all nine remaining upstreams at once

One intake task per upstream, then every part library in parallel: ripgrep, fzf, duff, gdu, eza,
bat, csvkit, jq, Miller. Each upstream's lanes stay inside `Original/<Upstream>/` (ADR-0004).

## Milestone 3 - Releases and cookbook

Numbered releases to nuget.org (`Snippy.Snip`, `Snippy.Snip.Api`, `Snippy.Snip.Mcp`, `Snippy.<Upstream>`),
and the Snippy cookbook gated on every recipe running against the release.
