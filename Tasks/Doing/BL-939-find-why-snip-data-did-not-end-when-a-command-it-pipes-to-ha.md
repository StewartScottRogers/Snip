---
id: BL-939
title: Find why snip data did not end when a command it pipes to had gone on Windows
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.UnitLibrary/CommandInput.cs, Original/Miller/Snip.Miller.UnitTests/CommandInputTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerPipedCommandDifferentialTests.cs]
requirement: none
created: 2026-12-24
completed:
---
# BL-939 — Find why snip data did not end when a command it pipes to had gone on Windows

## Goal

`snip data` on Windows always ends when a command it pipes to has gone without reading, as it does in nearly every run now.

## Context

Integration run 51652059498 (5078e42e, windows-latest, 2026-12-24): two tests of `MillerPipedCommandDifferentialTests` failed after 100 s and 115 s.

- `Run_CommandReadsNothingOf100000Records_FailsAsMlrDoesAtLast`, row `tee -p "exit 0" then put -q "end{print NR}"` over 100,000 records of `seqgen`.
- `Run_CommandReadsNothingOf100000Records_LosesNothingElse`, `-I put -q 'tee | "exit 0", $*; tee > "f", $*; print | "sort", $a; emit {"b": 1}' p`.

`RunAsync` gives snip 90 s and then kills it, so snip did not end in that time; the same rows take seconds otherwise, and the four other rows passed in the same run. The message in the log is only that
of the clean-up: `RunSnipInFolderAsync` deletes the folder while a killed process still holds it, and that `IOException` replaces the first one. The second log names `mlr-in-place-1352618974` as
still held. Both tests passed in run 51644978602 (026a0eda), and nothing of Miller changed in between, so it happens now and then. BL-674 (2548316b) added them; ADR-0359 describes `CommandInput`.
Whether snip hangs for good or was only very slow is not known. BL-872 is about the same class on Linux.

## Acceptance criteria

- [ ] A failing run of these tests reports its own error, with what snip had written until then, and not that of the clean-up.
- [ ] Notes state the cause, with a way to make it happen that was run on Windows, or the number of runs under load that did not show it.
- [ ] If snip can wait for ever, a unit test that failed before pins that it ends, and each row runs 50 times in a row on a busy Windows computer without a failure.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 3c914319 f4123085 a2e42711 45a3a303.
