---
description: Port one upstream utility (or one part of it) into Original/<Upstream>/, from scaffold to a working, differentially tested snip subcommand.
argument-hint: <upstream, e.g. Fd>  [part, e.g. Filters]
---
Port **$ARGUMENTS** into `Original/<Upstream>/` (the upstream names and folders are in the root
`CLAUDE.md` table; the pinned release is in `UpstreamVersions.json`).

This is the `/feature` pipeline aimed at one port. Run `/feature`'s stages, with these additions
specific to a port:

1. Before planning, confirm the upstream's licence is recorded as confirmed (ADR-0003). If it is
   not, stop: licence confirmation is its own task, filed by `task-planner`. eza is always ported
   from its documentation and observed behaviour, never from its source.

2. Confirm the target libraries (`Snip.<Upstream>.UnitLibrary` and any
   `Snip.<Upstream>.<Part>.UnitLibrary`) and their `.UnitTests` twins exist in `Snip.slnx`. If
   not, invoke `new-project`.

3. `port-architect` must additionally settle, and state in the plan:
   - the upstream options in scope, spelled exactly as the pinned release spells them (ADR-0002),
     with short aliases, argument forms and negations;
   - for each case, the fixture, the command line, and the exit code, stdout and stderr the pinned
     upstream binary produces, measured, not remembered;
   - the exit code of every failure path, as the upstream numbers it;
   - which code belongs in `Shared/` because another port needs it (ADR-0004), as a separate task.

4. `test-writer` writes the unit tests against fakes for every seam, and the differential tests
   (in `Snip.<Upstream>.IntegrationTests`, `[TestCategory("Integration")]`) that run Snip and the
   pinned upstream on the same fixture through `Conformance/Harness` and compare exit code, stdout
   and stderr byte for byte.

5. `port-implementer` writes the code. A project in `Original/<Upstream>/` references its own
   upstream's libraries, `Shared/` and `CommandLine/Abstractions`, nothing else horizontal. A need
   for another upstream's code is a stop-and-report, not a project reference.

6. `conformance-auditor` is mandatory here, not optional: a port is not done until its options,
   exit codes and output bytes have been compared against the pinned upstream.

Report at the end: the command registered in `CommandCatalogue.cs`, test counts (unit and
differential), the exit codes covered, and every upstream option still unported - as tasks filed by
`task-planner`, not as a footnote.
