---
id: BL-490
title: Read every Miller regex as Go does: move gdu's RE2 translator to Shared and use it in snip data
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-232]
touches: [Shared/GoRegex, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/Filters, Original/Gdu/Snip.Gdu.Scanner.UnitTests/Filters, Original/Miller/Snip.Miller.Formats.UnitLibrary/Abstractions, Original/Miller/Snip.Miller.Formats.UnitTests/Abstractions, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Boolean/MillerRegex.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/String/MillerRegex.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/String/GoRefusedRegexSyntax.cs, Original/Miller/Snip.Miller.Verbs.Basic.UnitLibrary/MillerRegex.cs, Original/Miller/Snip.Miller.Verbs.Reshape.UnitLibrary/MillerRegex.cs, Original/Miller/Snip.Miller.Verbs.Contracts.UnitLibrary/MillerRegex.cs, Original/Miller/Snip.Miller.Verbs.Contracts.UnitTests/MillerRegexTests.cs, Original/Miller/Snip.Miller.Verbs.Stats.UnitLibrary/Values/GoRegexErrorText.cs, Original/Miller/Snip.Miller.Verbs.Records.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Records.UnitTests/GrepVerbTests.cs, Snip.slnx, Directory.Build.props, .claude/skills/new-project/SKILL.md, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/Snip.Gdu.Scanner.UnitLibrary.csproj, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/CLAUDE.md, Original/Miller/Snip.Miller.Formats.UnitLibrary/Snip.Miller.Formats.UnitLibrary.csproj, Original/Miller/Snip.Miller.Formats.UnitLibrary/Xtab/XtabPairSplitter.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerSeparatorFlags.cs, Original/Miller/Snip.Miller.Options.UnitTests/MillerFlagTableTests.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Snip.Miller.Dsl.Functions.UnitLibrary.csproj, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests, Original/Miller/Snip.Miller.Verbs.Basic.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Basic.UnitTests/MillerRegexTests.cs, Original/Miller/Snip.Miller.Verbs.Reshape.UnitLibrary/Snip.Miller.Verbs.Reshape.UnitLibrary.csproj, Original/Miller/Snip.Miller.Verbs.Contracts.UnitLibrary/Snip.Miller.Verbs.Contracts.UnitLibrary.csproj, Original/Miller/Snip.Miller.Verbs.Stats.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Stats.UnitTests/Values/GoRegexErrorTextTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerRegexDifferentialTests.cs, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-490 — Read every Miller regex as Go does: move gdu's RE2 translator to Shared and use it in snip data

## Goal

Every regular expression `snip data` takes - separators, the DSL's `=~`, `sub`, `gsub`, `regextract`, `strmatchx`, `"..."i` literals, and the verbs' `-r` options - is accepted, refused and matched as mlr 6.24.0's Go `regexp` does, from one shared RE2 reader instead of six .NET error tables.

## Context

Found in BL-232. Measured with mlr 6.24.0: `mlr -n put 'end{print sub("abc","(?=a)","x")}'` ends with ``mlr: error parsing regexp: invalid or unsupported Perl syntax: `(?=` ``; snip prints `xabc`. `"abc"=~"(?=a)"` prints `true` in snip, and `sub("abc","a**","x")` prints .NET's message. The other way round, Go accepts `\p{Greek}`, `\Q*\E`, `\x{41}`, `\_` and `(?U)a+` and .NET refuses them.

Gdu already has the whole answer: `Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/Filters/GoRegex` parses Go's syntax and writes .NET patterns. ADR-0154 says moving it to `Shared/` is its own task once a third port needs it; ADR-0004 forbids referencing it from Miller. Differences to settle: it turns captures into plain groups, but the DSL needs `\0`..`\9`; it refuses script classes (BL-305); gdu was built with Go 1.27 and mlr with Go 1.26.10, which refuses multi-word scripts (`\p{Old_Italic}`) and newer ones; and it does not mirror `expression nests too deeply` and `expression too large`, which `GoRegexSyntax` in Snip.Miller.Formats does. Split this task if the move and Miller's adoption do not fit one run.

`grep` (BL-630, ADR-0256) already takes its errors from `GoRegexSyntax`, through a reference from `Snip.Miller.Verbs.Records` to Formats that goes away here, and compiles with `RegexOptions.NonBacktracking`, which must stay possible. It still reads `[[:alpha:]]`, `\d`, `\w` and `$` as .NET does.

## Acceptance criteria

- [x] A shared library with its own unit tests holds the Go regular expression reader and translator, and Snip.Gdu.Scanner uses it with its tests unchanged in meaning.
- [x] Miller's separators, DSL regex functions and regex verbs compile through it; the .NET error tables in the `MillerRegex` classes and `GoRegexErrorText` are gone.
- [x] Differential tests in Conformance/Miller compare the command lines in Context with the pinned mlr 6.24.0 and pass, captures included.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for every library changed.

## Notes

BL-632 made the string functions (`String/MillerRegex.cs`) compile with `RegexOptions.NonBacktracking` (ADR-0259), so a hostile pattern cannot take exponential time. The other `MillerRegex` classes still backtrack: keep that option in the shared reader and give it to all of them. `String/GoRefusedRegexSyntax.cs` words lookaround and backreferences as Go does and goes with the error tables.

Done (ADR-0263): `Shared/GoRegex` holds the reader. It translates a pattern into a program that `CompiledGoRegex`, a .NET `Regex`, runs with Go's NFA, not into a .NET pattern: .NET gives other groups for `(a*)+`, and its non-backtracking engine cannot say Go's `\b`. So `RegexOptions.NonBacktracking` is not used; matching is linear by construction, for every regex of `snip data`.

`touches` was widened to the project files that needed the new reference, the files that called the removed classes, the shared-layer list in `Directory.Build.props` and the new-project skill, and the ADRs this replaces. BL-625 also names the Formats project file; only one `ProjectReference` line changes there.

About 290,000 random patterns and texts gave the same match and groups (measured in this task, not kept as a test) as mlr's `strmatchx` with `CompiledGoRegex`.

The Miller differential run has one failure, `--ifs-regex "*"`, which is BL-587: mlr on Windows reads the `*` as file names. This change does not settle it.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: c5f823c9 d5c5e547 d50951d4 c6f0a6bf.
- 2026-12-23: Doing -> Done. Shared/GoRegex runs Go's regular expressions as Go does; snip disk and every regex of snip data use it (ADR-0263).
