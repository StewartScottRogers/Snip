---
id: BL-934
title: Take fd's --gen-completions in snip find
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Fd/Snip.Fd.Options.UnitLibrary/FdOptionCatalogue.cs, Original/Fd/Snip.Fd.Options.UnitLibrary/FdOptions.cs, Original/Fd/Snip.Fd.Options.UnitTests, Original/Fd/Snip.Fd.UnitLibrary/FdAiHelp.cs, Conformance/Fd, Original/Fd/Snip.Fd.UnitLibrary/Help, Original/Fd/Snip.Fd.UnitTests]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-934 — Take fd's --gen-completions in snip find

## Goal

`snip find` takes the hidden `--gen-completions` as fd 10.5.2 does.

## Context

Found in BL-903. `FdOptionCatalogue` names the options, but `snip find` refuses them as not yet ported. It prints a shell's completion script. fd's help does not name it. Measure each shell, the default when none is named, and the exit code.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: a hidden option that fd's help does not name, refused with a message. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- Differential tests in Snip.Conformance.Fd.IntegrationTests compare each option, its aliases, its combinations and each usage error with fd 10.5.2.
- Fd.md and `snip --ai-help find` describe the options, and the "Not yet ported" list no longer names them.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the changed libraries.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): a hidden option that fd's help does not name, refused with a message.
