---
id: BL-696
title: Port mlr help --as-json and MLR_HELP_JSON to snip data
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.Help.UnitLibrary, Original/Miller/Snip.Miller.Help.UnitTests, Original/Miller/Snip.Miller.UnitLibrary/MillerHelpTopics.cs, Original/Miller/Snip.Miller.UnitTests/MillerHelpTests.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerAiHelp.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerHelpDifferentialTests.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerHelp.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRun.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerComparer.cs, Documentation/Product/Upstreams/Miller.md, Documentation/Planning/Decisions/ADR-0551-snip-data-s-json-help-is-mlr-s-catalogue-copied-and-printed-whole.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-23
completed: 2026-12-27
---
# BL-696 — Port mlr help --as-json and MLR_HELP_JSON to snip data

## Goal

snip data help --as-json, and help with MLR_HELP_JSON set, print mlr 6.24.0's JSON.

## Context

`--as-json` anywhere after `help` answers not yet ported, exit 2, since BL-425. `MLR_HELP_JSON` is ignored: the plain text is printed. Upstream: `pkg/terminals/help/entry_json.go` at v6.24.0. Measured: `MLR_HELP_JSON=1 mlr help keyword all` prints a JSON array of one object with `name` and `help`.

## Acceptance criteria

- [x] help --as-json with no topic, with verb cat, function abs and keyword all, and help keyword all with MLR_HELP_JSON=1, match mlr 6.24.0 byte for byte, in MillerHelpDifferentialTests or a unit test pinned from mlr.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Help.UnitLibrary,Snip.Miller.UnitLibrary passes every gate.

## Notes

- `touches` widened: `MillerComparer.cs` removes `MLR_HELP_JSON` from the differential runs' environment, and `Miller.md` and ADR-0551 record the behaviour. No task in Doing named them.
- mlr's catalogue and index are embedded as printed (ADR-0551). The catalogue also lists `--zstdin`, which a run still refuses.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to work more deferred tasks
- 2026-12-27: Backlog -> Doing. Criteria at claim: 367fdcd5 84305944.
- 2026-12-27: Doing -> Done. snip data help --as-json and MLR_HELP_JSON print mlr 6.24.0's JSON; 98 help differential tests pass.
