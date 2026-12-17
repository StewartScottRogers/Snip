# ADR-0004 — One upstream never references another

- **Status:** Accepted
- **Date:** 2026-12-16
- **Decided by:** Stewart (as many agents as possible at once), rule decided by Claude under his delegation

## Context

The dark factory runs many lanes at once, and the board never gives two lanes tasks whose `touches`
overlap. Overlap comes from shared files, and from libraries that depend on each other's
half-finished code. Stewart asked for one C# library project per upstream, and more projects
wherever that improves parallelism.

## Decision

- Each upstream lives in `Original/<Upstream>/`: `Snip.<Upstream>.UnitLibrary` holds its
  `ISnipCommand` and wires the part libraries (`Snip.<Upstream>.<Part>.UnitLibrary`) beside it.
  Large upstreams are split along their own seams (ripgrep's crates; jq's lexer, parser, evaluator
  and builtins; Miller's formats, verbs and DSL; one project per csvkit tool).
- A project in `Original/<Upstream>/` references only `Snip.<Upstream>.*` projects and the shared
  layers: `Snip.Command.Abstractions`, `Snip.Output`, `Snip.Globset`, `Snip.Ignore`, `Snip.Walk`.
- Outside `Original/`, only `Snip.Composition` (and tests) references a port; the hosts reach every
  command through `CommandCatalogue`.
- `Directory.Build.props` (`VerifyUpstreamIsolation`) fails the build when either rule is broken.
- Registration files are one line per entry and `merge=union`: `CommandCatalogue.cs`, `Snip.slnx`,
  the ADR index.

## Consequences

Good: lanes on different upstreams never block each other; about 75 libraries give the board room
for dozens of concurrent lanes. Bad: code two ports both need must move to `Shared/` first, as its
own task, and a change to a shared layer touches every lane.
