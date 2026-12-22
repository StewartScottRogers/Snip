---
id: BL-157
title: Add differential tests for snip csv against csvkit 2.2.0
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-156]
touches: [Conformance/Csvkit/Snip.Conformance.Csvkit.IntegrationTests, Snip.slnx]
requirement: none
created: 2026-12-17
completed: 2026-12-21
---
# BL-157 — Add differential tests for snip csv against csvkit 2.2.0

## Goal

Conformance/Csvkit holds differential cases for every ported csvkit tool, run through Conformance/Harness, ending Inconclusive while no csvkit installation is supplied (ADR-0015, ADR-0066).

## Context

Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per csvkit tool). Inventory: Documentation/Product/Upstreams/Csvkit.md. csvkit and agate are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source with a unit test citing the source line. Filed by BL-025. Model the project on Conformance/Fd/Snip.Conformance.Fd.IntegrationTests (new-project skill; every test carries TestCategory Integration). One file per tool's cases. Fixtures must give the same bytes on Windows, Linux and macOS (line endings fixed in the fixture, no paths in output).

## Acceptance criteria

- [x] Snip.Conformance.Csvkit.IntegrationTests exists in Conformance/Csvkit and in Snip.slnx, and dotnet build is clean.
- [x] At least three cases per ported tool (eleven tools) run through the harness and end Inconclusive when no csvkit is on the path, without failing.
- [x] dotnet test --filter "TestCategory!=Integration" stays green.

## Notes

- "Eleven tools" matches CsvkitTools.ByName: csvclean, csvcut, csvformat, csvgrep, csvjoin, csvjson, csvlook, csvsort, csvstack, csvstat and in2csv run. csvsql, sql2csv and csvpy are BL-335 and have no cases here.
- No csvkit was found on 2026-12-21 (PATH, uv's tools, cache and Pythons, and WSL Ubuntu searched), so no case has been compared with csvkit yet.
- The cases were run against a throwaway stand-in that forwards to snip: they passed, and the 12 csvcut cases failed when it wrote one extra byte. That checks the plumbing, not conformance.
- Not settled: which line endings csvkit writes to a redirected standard output on Windows. snip writes LF there.

## Log

- 2026-12-17: Created.
- 2026-12-21: Backlog -> Doing. Criteria at claim: d25ca639 e28e8e4f 870c6d54.
- 2026-12-21: Doing -> Done. 85 differential cases cover snip csv's eleven wired tools and end Inconclusive until a csvkit 2.2.0 is supplied
