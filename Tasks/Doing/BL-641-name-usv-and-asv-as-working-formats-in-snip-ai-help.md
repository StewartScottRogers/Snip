---
id: BL-641
title: Name USV and ASV as working formats in snip --ai-help
priority: Normal
assignee: Claude
pipeline: docs
depends-on: [BL-629]
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerAiHelp.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-641 — Name USV and ASV as working formats in snip --ai-help

## Goal

`snip --ai-help` says of USV and ASV what `snip data` does.

## Context

Found in BL-621. `MillerAiHelp` says "USV/ASV ... not yet ported (exit 2)", but ASV has matched mlr since BL-422 and USV since BL-621. BL-629 rebuilds the format list from the format catalogues, and USV and ASV are not catalogue formats: they are flags (`--iusv`, `--ousv`, `--usv`, `--iasv`, `--oasv`, `--asv` and their `lite` forms) that choose CSV Lite with other separators. If BL-629 already put this right, check it and close this.

## Acceptance criteria

- [ ] The Miller section of `snip --ai-help` lists `--iusv`, `--ousv`, `--usv`, `--iasv`, `--oasv` and `--asv` as working and nowhere calls USV or ASV unported.
- [ ] dotnet build is clean and the fast tests are green.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 385c0324 afa6a2f6.
