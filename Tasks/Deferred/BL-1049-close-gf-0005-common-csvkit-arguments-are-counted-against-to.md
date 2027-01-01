---
id: BL-1049
title: Close GF-0005: Common csvkit arguments are counted against tools that refuse them upstream (on linux)
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: []
requirement: none
created: 2027-01-01
completed:
---
# BL-1049 — Close GF-0005: Common csvkit arguments are counted against tools that refuse them upstream (on linux)

## Goal

Snip behaves as csvkit 2.2.0 does for every item of gap finding GF-0005 (Common csvkit arguments are counted against tools that refuse them upstream), so a later gap analysis measures each of `options:csvkit:csvclean:--blanks`, `options:csvkit:csvclean:--date-format`, `options:csvkit:csvclean:--datetime-format`, `options:csvkit:csvclean:--locale`, `options:csvkit:csvclean:--no-inference`, `options:csvkit:csvclean:--no-leading-zeroes`, `options:csvkit:csvclean:--null-value`, `options:csvkit:csvclean:--snifflimit`, `options:csvkit:csvcut:--blanks`, `options:csvkit:csvcut:--date-format`, `options:csvkit:csvcut:--datetime-format`, `options:csvkit:csvcut:--locale`, `options:csvkit:csvcut:--no-inference`, `options:csvkit:csvcut:--no-leading-zeroes`, `options:csvkit:csvcut:--null-value`, `options:csvkit:csvcut:--snifflimit`, `options:csvkit:csvformat:--blanks`, `options:csvkit:csvformat:--date-format`, `options:csvkit:csvformat:--datetime-format`, `options:csvkit:csvformat:--no-inference`, `options:csvkit:csvformat:--no-leading-zeroes`, `options:csvkit:csvformat:--null-value`, `options:csvkit:csvformat:--snifflimit`, `options:csvkit:csvgrep:--blanks`, `options:csvkit:csvgrep:--date-format`, `options:csvkit:csvgrep:--datetime-format`, `options:csvkit:csvgrep:--locale`, `options:csvkit:csvgrep:--no-inference`, `options:csvkit:csvgrep:--no-leading-zeroes`, `options:csvkit:csvgrep:--null-value`, `options:csvkit:csvgrep:--snifflimit`, `options:csvkit:csvstack:--blanks`, `options:csvkit:csvstack:--date-format`, `options:csvkit:csvstack:--datetime-format`, `options:csvkit:csvstack:--locale`, `options:csvkit:csvstack:--no-inference`, `options:csvkit:csvstack:--no-leading-zeroes`, `options:csvkit:csvstack:--null-value`, `options:csvkit:csvstack:--snifflimit` as `match`.

## Context

- Finding: GF-0005, filed by the gap analysis office.
- Area: options. Severity: Low. Introduced in: not stated upstream.
- Platform: linux, measured against the csvkit 2.2.0 release binary by the gap-platforms workflow (.github/workflows/gap-platforms.yml). This gap is linux's own: Windows does not show it.
- Lanes test only on Windows, so a lane cannot see this gap pass locally. The proof is the gap-platforms workflow (run it on the branch: gh workflow run gap-platforms.yml -f ref=<branch>) or the CI job on linux passing a test that pins each item; write those tests platform-neutral or mark them for linux.
- Items: `options:csvkit:csvclean:--blanks`, `options:csvkit:csvclean:--date-format`, `options:csvkit:csvclean:--datetime-format`, `options:csvkit:csvclean:--locale`, `options:csvkit:csvclean:--no-inference`, `options:csvkit:csvclean:--no-leading-zeroes`, `options:csvkit:csvclean:--null-value`, `options:csvkit:csvclean:--snifflimit`, `options:csvkit:csvcut:--blanks`, `options:csvkit:csvcut:--date-format`, `options:csvkit:csvcut:--datetime-format`, `options:csvkit:csvcut:--locale`, `options:csvkit:csvcut:--no-inference`, `options:csvkit:csvcut:--no-leading-zeroes`, `options:csvkit:csvcut:--null-value`, `options:csvkit:csvcut:--snifflimit`, `options:csvkit:csvformat:--blanks`, `options:csvkit:csvformat:--date-format`, `options:csvkit:csvformat:--datetime-format`, `options:csvkit:csvformat:--no-inference`, `options:csvkit:csvformat:--no-leading-zeroes`, `options:csvkit:csvformat:--null-value`, `options:csvkit:csvformat:--snifflimit`, `options:csvkit:csvgrep:--blanks`, `options:csvkit:csvgrep:--date-format`, `options:csvkit:csvgrep:--datetime-format`, `options:csvkit:csvgrep:--locale`, `options:csvkit:csvgrep:--no-inference`, `options:csvkit:csvgrep:--no-leading-zeroes`, `options:csvkit:csvgrep:--null-value`, `options:csvkit:csvgrep:--snifflimit`, `options:csvkit:csvstack:--blanks`, `options:csvkit:csvstack:--date-format`, `options:csvkit:csvstack:--datetime-format`, `options:csvkit:csvstack:--locale`, `options:csvkit:csvstack:--no-inference`, `options:csvkit:csvstack:--no-leading-zeroes`, `options:csvkit:csvstack:--null-value`, `options:csvkit:csvstack:--snifflimit`.
- Pinned upstream: csvkit 2.2.0 (UpstreamVersions.json); port from Original/ as the port pipeline does.
- Yardstick: the csvkit 2.2.0 release tarball (no options inventory names its documents yet).
- Touches: none. The finding named no Snip project outside the office, so this task has no touches and runs alone.
- The gap closes only when a later gap analysis re-measures every item as `match`, never because this task reaches Done.

Evidence, copied from the finding:

Expected 'docs: a known option'. Actual: exit 2, '<tool>: error: unrecognized arguments: <option>'. Reproduce on linux: snip csv csvclean --blanks. csvkit 2.2.0 answers the same way by its source. csvclean, csvcut, csvgrep and csvstack set override_flags to include 'L' and 'I', and csvformat includes 'I'. In csvkit/cli.py, 'I' removes --no-inference, --blanks, --null-value, --date-format, --datetime-format and --no-leading-zeroes, and 'L' removes --locale. --snifflimit is defined only in csvjoin, csvjson, csvlook, csvpy, csvsort, csvsql, csvstat and in2csv. docs/common_arguments.rst says 'Not every argument is supported by every tool'.

Suggestion, copied from the finding:

Change nothing in Snip: refusing these matches csvkit 2.2.0, and Snip's tool tests already assert some of these refusals. The gap office should list these 39 keys as not-an-option in its exclusions, or build each csvkit tool's inventory from the arguments that tool accepts.

## Acceptance criteria

- [ ] `options:csvkit:csvclean:--blanks`: Snip answers what csvkit 2.2.0 answers on linux, `docs: a known option`, so the item measures `match`.
- [ ] `options:csvkit:csvclean:--date-format`: Snip answers what csvkit 2.2.0 answers on linux, `docs: a known option`, so the item measures `match`.
- [ ] `options:csvkit:csvclean:--datetime-format`: Snip answers what csvkit 2.2.0 answers on linux, `docs: a known option`, so the item measures `match`.
- [ ] `options:csvkit:csvclean:--locale`: Snip answers what csvkit 2.2.0 answers on linux, `docs: a known option`, so the item measures `match`.
- [ ] `options:csvkit:csvclean:--no-inference`: Snip answers what csvkit 2.2.0 answers on linux, `docs: a known option`, so the item measures `match`.
- [ ] `options:csvkit:csvclean:--no-leading-zeroes`: Snip answers what csvkit 2.2.0 answers on linux, `docs: a known option`, so the item measures `match`.
- [ ] `options:csvkit:csvclean:--null-value`: Snip answers what csvkit 2.2.0 answers on linux, `docs: a known option`, so the item measures `match`.
- [ ] `options:csvkit:csvclean:--snifflimit`: Snip answers what csvkit 2.2.0 answers on linux, `docs: a known option`, so the item measures `match`.
- [ ] `options:csvkit:csvcut:--blanks`: Snip answers what csvkit 2.2.0 answers on linux, `docs: a known option`, so the item measures `match`.
- [ ] `options:csvkit:csvcut:--date-format`: Snip answers what csvkit 2.2.0 answers on linux, `docs: a known option`, so the item measures `match`.
- [ ] `options:csvkit:csvcut:--datetime-format`: Snip answers what csvkit 2.2.0 answers on linux, `docs: a known option`, so the item measures `match`.
- [ ] `options:csvkit:csvcut:--locale`: Snip answers what csvkit 2.2.0 answers on linux, `docs: a known option`, so the item measures `match`.
- [ ] `options:csvkit:csvcut:--no-inference`: Snip answers what csvkit 2.2.0 answers on linux, `docs: a known option`, so the item measures `match`.
- [ ] `options:csvkit:csvcut:--no-leading-zeroes`: Snip answers what csvkit 2.2.0 answers on linux, `docs: a known option`, so the item measures `match`.
- [ ] `options:csvkit:csvcut:--null-value`: Snip answers what csvkit 2.2.0 answers on linux, `docs: a known option`, so the item measures `match`.
- [ ] `options:csvkit:csvcut:--snifflimit`: Snip answers what csvkit 2.2.0 answers on linux, `docs: a known option`, so the item measures `match`.
- [ ] `options:csvkit:csvformat:--blanks`: Snip answers what csvkit 2.2.0 answers on linux, `docs: a known option`, so the item measures `match`.
- [ ] `options:csvkit:csvformat:--date-format`: Snip answers what csvkit 2.2.0 answers on linux, `docs: a known option`, so the item measures `match`.
- [ ] `options:csvkit:csvformat:--datetime-format`: Snip answers what csvkit 2.2.0 answers on linux, `docs: a known option`, so the item measures `match`.
- [ ] `options:csvkit:csvformat:--no-inference`: Snip answers what csvkit 2.2.0 answers on linux, `docs: a known option`, so the item measures `match`.
- [ ] `options:csvkit:csvformat:--no-leading-zeroes`: Snip answers what csvkit 2.2.0 answers on linux, `docs: a known option`, so the item measures `match`.
- [ ] `options:csvkit:csvformat:--null-value`: Snip answers what csvkit 2.2.0 answers on linux, `docs: a known option`, so the item measures `match`.
- [ ] `options:csvkit:csvformat:--snifflimit`: Snip answers what csvkit 2.2.0 answers on linux, `docs: a known option`, so the item measures `match`.
- [ ] `options:csvkit:csvgrep:--blanks`: Snip answers what csvkit 2.2.0 answers on linux, `docs: a known option`, so the item measures `match`.
- [ ] `options:csvkit:csvgrep:--date-format`: Snip answers what csvkit 2.2.0 answers on linux, `docs: a known option`, so the item measures `match`.
- [ ] `options:csvkit:csvgrep:--datetime-format`: Snip answers what csvkit 2.2.0 answers on linux, `docs: a known option`, so the item measures `match`.
- [ ] `options:csvkit:csvgrep:--locale`: Snip answers what csvkit 2.2.0 answers on linux, `docs: a known option`, so the item measures `match`.
- [ ] `options:csvkit:csvgrep:--no-inference`: Snip answers what csvkit 2.2.0 answers on linux, `docs: a known option`, so the item measures `match`.
- [ ] `options:csvkit:csvgrep:--no-leading-zeroes`: Snip answers what csvkit 2.2.0 answers on linux, `docs: a known option`, so the item measures `match`.
- [ ] `options:csvkit:csvgrep:--null-value`: Snip answers what csvkit 2.2.0 answers on linux, `docs: a known option`, so the item measures `match`.
- [ ] `options:csvkit:csvgrep:--snifflimit`: Snip answers what csvkit 2.2.0 answers on linux, `docs: a known option`, so the item measures `match`.
- [ ] `options:csvkit:csvstack:--blanks`: Snip answers what csvkit 2.2.0 answers on linux, `docs: a known option`, so the item measures `match`.
- [ ] `options:csvkit:csvstack:--date-format`: Snip answers what csvkit 2.2.0 answers on linux, `docs: a known option`, so the item measures `match`.
- [ ] `options:csvkit:csvstack:--datetime-format`: Snip answers what csvkit 2.2.0 answers on linux, `docs: a known option`, so the item measures `match`.
- [ ] `options:csvkit:csvstack:--locale`: Snip answers what csvkit 2.2.0 answers on linux, `docs: a known option`, so the item measures `match`.
- [ ] `options:csvkit:csvstack:--no-inference`: Snip answers what csvkit 2.2.0 answers on linux, `docs: a known option`, so the item measures `match`.
- [ ] `options:csvkit:csvstack:--no-leading-zeroes`: Snip answers what csvkit 2.2.0 answers on linux, `docs: a known option`, so the item measures `match`.
- [ ] `options:csvkit:csvstack:--null-value`: Snip answers what csvkit 2.2.0 answers on linux, `docs: a known option`, so the item measures `match`.
- [ ] `options:csvkit:csvstack:--snifflimit`: Snip answers what csvkit 2.2.0 answers on linux, `docs: a known option`, so the item measures `match`.
- [ ] The gap-platforms workflow run on the branch (or the CI job on linux) passes for the named items; lanes test only on Windows, so a green Windows run alone does not close this task.
- [ ] `dotnet build -warnaserror` is clean and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) are green.
- [ ] When an option is added or changed, `snip --ai-help` is kept right (CLAUDE.md).

## Notes

## Log

- 2027-01-01: Created.
- 2027-01-01: Backlog -> Deferred. Not a Snip fault: csvkit 2.2.0 refuses these too (GF-0005). The keys are now excluded in the gap branch's exclusions.json; nothing to look at again.
