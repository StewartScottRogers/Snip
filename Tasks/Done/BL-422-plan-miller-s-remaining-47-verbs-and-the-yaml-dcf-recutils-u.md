---
id: BL-422
title: Plan Miller's remaining 47 verbs and the YAML, DCF, recutils, USV/ASV, box and gen formats into part libraries
priority: Normal
assignee: Claude
pipeline: docs
depends-on: [BL-176]
touches: [Documentation/Planning/Decisions, Tasks/Backlog, Documentation/Product/Upstreams/Miller.md]
requirement: none
created: 2026-12-18
completed: 2026-12-22
---
# BL-422 — Plan Miller's remaining 47 verbs and the YAML, DCF, recutils, USV/ASV, box and gen formats into part libraries

## Goal

Miller's 47 verbs that snip data does not yet port, and its YAML, DCF, recutils, USV/ASV, box and gen formats, are planned into part libraries and filed as port tasks.

## Context

BL-176 wired snip data over the 27 verbs in Snip.Miller.Verbs.Basic, .Reshape, .Stats, .Join, the DSL's put and filter, and nothing (in Snip.Miller.UnitLibrary/VerbWiring). Every other verb that mlr -l lists answers 'snip data: verb X is not yet ported from Miller.' with exit 2 (ADR-0168, MillerVerbCatalogue). Snip.Miller.Formats throws FormatNotYetPortedException for yaml, box, dcf, recutils, gen and dkvpx. Group the verbs into part libraries that two lanes can build against fixed interfaces (root CLAUDE.md, Parallelism; ADR-0075 for the existing split). Name the IMillerVerb adapter each family needs in VerbWiring, then file one port task per library with the board script. Measure each verb's usage text with the pinned mlr 6.24.0 before pinning any output.

## Acceptance criteria

- [x] An ADR in Documentation/Planning/Decisions names each remaining verb's part library and each format's home.
- [x] One Backlog task per planned library or format exists, each depending on this task, with touches that do not overlap.
- [x] Every verb mlr 6.24.0 -l lists is ported or named in a filed task.

## Notes

- Filed BL-607 to BL-628; ADR-0233 has the table of verbs, formats and libraries. A script compared the `touches` of every pair: the only shared paths are between a task and one it depends on, so no two can run at the same time on the same file.
- Counted from `mlr -l` (74) less the 27 in the three catalogues, the DSL, join and nothing: 47, and each is in the ADR's table once.
- Box is ported (BL-519) and ASV matches mlr in the four command lines tried. USV writes and reads wrong bytes, so BL-621 is a fix, not a port.
- `case` changes letter case and writes no file. Of the 47, only `tee` and `split` write files, and only `tee -p` starts a program.
- `touches` widened by `Documentation/Product/Upstreams/Miller.md`: it said 48 verbs were still to be planned. No task in Doing names it.
- No production code changed, so nothing was built or tested.

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: b20d48bf 8b09c3a8 22ecb472.
- 2026-12-22: Doing -> Done. ADR-0233 places the 47 remaining verbs and the formats left; BL-607 to BL-628 port them.
