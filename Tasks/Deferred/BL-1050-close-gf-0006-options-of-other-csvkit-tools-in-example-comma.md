---
id: BL-1050
title: Close GF-0006: Options of other csvkit tools in example commands are read as csvclean and csvcut options (on linux)
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: []
requirement: none
created: 2027-01-01
completed:
---
# BL-1050 — Close GF-0006: Options of other csvkit tools in example commands are read as csvclean and csvcut options (on linux)

## Goal

Snip behaves as csvkit 2.2.0 does for every item of gap finding GF-0006 (Options of other csvkit tools in example commands are read as csvclean and csvcut options), so a later gap analysis measures each of `options:csvkit:csvclean:--count`, `options:csvkit:csvcut:--query` as `match`.

## Context

- Finding: GF-0006, filed by the gap analysis office.
- Area: options. Severity: Low. Introduced in: not stated upstream.
- Platform: linux, measured against the csvkit 2.2.0 release binary by the gap-platforms workflow (.github/workflows/gap-platforms.yml). This gap is linux's own: Windows does not show it.
- Lanes test only on Windows, so a lane cannot see this gap pass locally. The proof is the gap-platforms workflow (run it on the branch: gh workflow run gap-platforms.yml -f ref=<branch>) or the CI job on linux passing a test that pins each item; write those tests platform-neutral or mark them for linux.
- Items: `options:csvkit:csvclean:--count`, `options:csvkit:csvcut:--query`.
- Pinned upstream: csvkit 2.2.0 (UpstreamVersions.json); port from Original/ as the port pipeline does.
- Yardstick: the csvkit 2.2.0 release tarball (no options inventory names its documents yet).
- Touches: none. The finding named no Snip project outside the office, so this task has no touches and runs alone.
- The gap closes only when a later gap analysis re-measures every item as `match`, never because this task reaches Done.

Evidence, copied from the finding:

Expected 'docs: a known option'. Actual: exit 2, 'unrecognized arguments: --count' and '--query'. Reproduce on linux: snip csv csvclean --count ; snip csv csvcut --query. The only sources are examples that pipe to another tool: docs/scripts/csvclean.rst has 'csvclean -a examples/bad.csv 2>&1 >/dev/null | csvstat --count', and docs/scripts/csvcut.rst has "csvcut -c 1 ... | csvsql --query 'SELECT ...'".

Suggestion, copied from the finding:

Change nothing in Snip: these belong to csvstat and csvsql. The gap office should list both keys as not-an-option in its exclusions.

## Acceptance criteria

- [ ] `options:csvkit:csvclean:--count`: Snip answers what csvkit 2.2.0 answers on linux, `docs: a known option`, so the item measures `match`.
- [ ] `options:csvkit:csvcut:--query`: Snip answers what csvkit 2.2.0 answers on linux, `docs: a known option`, so the item measures `match`.
- [ ] The gap-platforms workflow run on the branch (or the CI job on linux) passes for the named items; lanes test only on Windows, so a green Windows run alone does not close this task.
- [ ] `dotnet build -warnaserror` is clean and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) are green.
- [ ] When an option is added or changed, `snip --ai-help` is kept right (CLAUDE.md).

## Notes

## Log

- 2027-01-01: Created.
- 2027-01-01: Backlog -> Deferred. Not a Snip fault: these are csvstat and csvsql options from piped examples (GF-0006), now excluded on the gap branch.
