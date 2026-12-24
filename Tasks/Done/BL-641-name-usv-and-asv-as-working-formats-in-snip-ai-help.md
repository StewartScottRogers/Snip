---
id: BL-641
title: Name USV and ASV as working formats in snip --ai-help
priority: Normal
assignee: Claude
pipeline: docs
depends-on: [BL-629]
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerAiHelp.cs, Original/Miller/Snip.Miller.UnitTests/MillerAiHelpTests.cs]
requirement: none
created: 2026-12-22
completed: 2026-12-24
---
# BL-641 — Name USV and ASV as working formats in snip --ai-help

## Goal

`snip --ai-help` says of USV and ASV what `snip data` does.

## Context

Found in BL-621. `MillerAiHelp` says "USV/ASV ... not yet ported (exit 2)", but ASV has matched mlr since BL-422 and USV since BL-621. BL-629 rebuilds the format list from the format catalogues, and USV and ASV are not catalogue formats: they are flags (`--iusv`, `--ousv`, `--usv`, `--iasv`, `--oasv`, `--asv` and their `lite` forms) that choose CSV Lite with other separators. If BL-629 already put this right, check it and close this.

## Acceptance criteria

- [x] The Miller section of `snip --ai-help` lists `--iusv`, `--ousv`, `--usv`, `--iasv`, `--oasv` and `--asv` as working and nowhere calls USV or ASV unported.
- [x] dotnet build is clean and the fast tests are green.

## Notes

- BL-629 had already taken USV and ASV out of the unported list, but nothing named their flags. The section now does, `lite` forms included, and says that `-i`, `-o` and `--io` take neither name.
- Measured against mlr 6.24.0 (exit code, stdout, stderr): all twelve USV and ASV flags match, reading and writing, and mlr also refuses `-i usv` and the like. Every "not yet ported" claim still answers exit 2; the colour claims sampled, `head` on endless input and every example match too.
- `touches` widened to `MillerAiHelpTests.cs`, for the unit test that pins the flags.
- `--cpuprofile` and `--traceprofile` are accepted and ignored: BL-718 already covers that.

## Log

- 2026-12-22: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 385c0324 afa6a2f6.
- 2026-12-24: Doing -> Done. snip --ai-help data names the USV and ASV flags as working, measured against mlr 6.24.0
