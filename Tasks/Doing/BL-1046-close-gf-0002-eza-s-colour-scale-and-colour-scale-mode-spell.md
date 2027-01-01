---
id: BL-1046
title: Close GF-0002: eza's --colour-scale and --colour-scale-mode spellings are unknown to snip list (on linux)
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Snip.Eza.Options.UnitLibrary, Snip.Eza.Options.UnitTests]
requirement: none
created: 2027-01-01
completed:
---
# BL-1046 — Close GF-0002: eza's --colour-scale and --colour-scale-mode spellings are unknown to snip list (on linux)

## Goal

Snip behaves as eza v0.23.5 does for every item of gap finding GF-0002 (eza's --colour-scale and --colour-scale-mode spellings are unknown to snip list), so a later gap analysis measures each of `options:eza:--colour-scale`, `options:eza:--colour-scale-mode` as `match`.

## Context

- Finding: GF-0002, filed by the gap analysis office.
- Area: options. Severity: Medium. Introduced in: not stated upstream.
- Platform: linux, measured against the eza v0.23.5 release binary by the gap-platforms workflow (.github/workflows/gap-platforms.yml). This gap is linux's own: Windows does not show it.
- Lanes test only on Windows, so a lane cannot see this gap pass locally. The proof is the gap-platforms workflow (run it on the branch: gh workflow run gap-platforms.yml -f ref=<branch>) or the CI job on linux passing a test that pins each item; write those tests platform-neutral or mark them for linux.
- Items: `options:eza:--colour-scale`, `options:eza:--colour-scale-mode`.
- Pinned upstream: eza v0.23.5 (UpstreamVersions.json); port from Original/ as the port pipeline does.
- Yardstick: the eza v0.23.5 release tarball (no options inventory names its documents yet).
- The gap closes only when a later gap analysis re-measures every item as `match`, never because this task reaches Done.

Evidence, copied from the finding:

Expected 'docs: a known option' (man/eza.1.md lists '`--color-scale`, `--colour-scale`' and '`--color-scale-mode=MODE`, `--colour-scale-mode=MODE`'). Actual: exit 2, "error: unexpected argument '--colour-scale' found ... a similar argument exists: '--color-scale'", and the same for --colour-scale-mode. Reproduce on linux: snip list --colour-scale ; snip list --colour-scale-mode.

Suggestion, copied from the finding:

In Snip.Eza.Options.UnitLibrary, add 'colour-scale' -> 'color-scale' and 'colour-scale-mode' -> 'color-scale-mode' to EzaOptionTable.HiddenAliases, which already maps 'colour' to 'color' (man/eza.1.md, the display options). Test that each spelling behaves as the 'color' one does. Keep --ai-help right for the options this changes (CLAUDE.md).

## Acceptance criteria

- [ ] `options:eza:--colour-scale`: Snip answers what eza v0.23.5 answers on linux, `docs: a known option`, so the item measures `match`.
- [ ] `options:eza:--colour-scale-mode`: Snip answers what eza v0.23.5 answers on linux, `docs: a known option`, so the item measures `match`.
- [ ] The gap-platforms workflow run on the branch (or the CI job on linux) passes for the named items; lanes test only on Windows, so a green Windows run alone does not close this task.
- [ ] `dotnet build -warnaserror` is clean and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) are green.
- [ ] When an option is added or changed, `snip --ai-help` is kept right (CLAUDE.md).

## Notes

## Log

- 2027-01-01: Created.
- 2027-01-01: Backlog -> Doing. Criteria at claim: 29bf3fd7 d2760b80 8b83e917 1fd5de8c c7f6ae5c.
