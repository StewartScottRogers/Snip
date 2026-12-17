---
id: BL-079
title: Wire snip fuzzy: FzfCommand composes the fzf parts for filter mode
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-075, BL-076, BL-077, BL-078]
touches: [Original/Fzf/Snip.Fzf.UnitLibrary, Original/Fzf/Snip.Fzf.UnitTests, Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfOptionSetters.cs, Original/Fzf/Snip.Fzf.Options.UnitTests/FzfOptionsParserTests.cs]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-079 — Wire snip fuzzy: FzfCommand composes the fzf parts for filter mode

## Goal

snip fuzzy -f QUERY runs for real: FzfCommand composes Snip.Fzf.Options, Query, Algorithm and Filter and returns fzf 0.76.0's output and exit codes, replacing NotYetPorted.

## Context

Snip.Fzf.UnitLibrary is wiring only (its CLAUDE.md; Fd's FdCommand, BL-010, is the model). Map the parsed options to the Filter and Query settings, read FZF_DEFAULT_OPTS / FZF_DEFAULT_OPTS_FILE through the Options seams from the real environment at the edge, and report option errors on stderr with exit 2. Without -f/--filter fzf needs a terminal: until the interactive finder is ported, that mode answers through NotYetPorted.Report (exit 2), and --bash/--zsh/--fish/--nushell, --man and the interactive finder are filed as follow-up tasks. Measurements: Documentation/Product/Upstreams/Fzf.md.

## Acceptance criteria

- [x] printf lines | snip fuzzy -f main prints what fzf 0.76.0 prints for the same input (Fzf.md's Filter mode table), with exit 0, and exit 1 when nothing matches.
- [x] An option error prints fzf's message on stderr and exits 2; --version prints fzf's version line and --help fzf's help text as measured from the pinned binary.
- [x] FzfCommand returns IsPorted true and an AiHelp listing the options snip fuzzy takes and its exit codes, so snip --ai-help shows them; running without -f still reports not yet ported.
- [x] FzfCommand no longer calls NotYetPorted for filter mode; Snip.Fzf.UnitTests cover the wiring.
- [x] Follow-up tasks are filed for the interactive finder, --man and the shell integration scripts.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Fzf.UnitLibrary passes every gate.

## Notes

- From BL-078 (ADR-0049): parse the --filter query with `FzfQuerySettings.WithPositions = true` before calling `FzfFilter.RunAsync`; fzf ranks by the backtraced match start, which Snip.Fzf.Query reports only with positions. Map --with-nth/--accept-nth templates (non-range expressions) here too.
- Touches widened from FzfCommand.cs and the csproj to the whole Snip.Fzf.UnitLibrary (new files FzfFilterMode.cs, FzfHelpText.cs, FzfAiHelp.cs, FzfDiskDefaultOptionsFile.cs) and to Snip.Fzf.Options' FzfOptionSetters.cs and FzfOptionsParserTests.cs; no task in Doing on origin/work/dark-factory named them.
- Measured with the pinned fzf 0.76.0: the last of --version/--help/--man/--bash/--zsh/--fish/--nushell wins (`--version --help` prints help, `--help --version` the version, `-f x --version` the version); --scheme resets the tiebreak (default -> length, path -> pathname,length, history -> index) and a later --tiebreak wins. Snip.Fzf.Options now models both in FzfOptionSetters.
- FzfFilterMode maps options to FzfQuerySettings (WithPositions always true, per ADR-0049; Forward follows the first begin/end tiebreak, as fzf's core does) and FzfFilterSettings. --with-nth/--accept-nth templates, --man, shell scripts and the interactive finder answer through NotYetPorted (filed as BL-163, BL-159, BL-160, BL-161).
- FzfDiskDefaultOptionsFile is the real-disk edge, [ExcludeFromCodeCoverage] like DiskDuffFileSystem, since its not-found text is per platform (Windows text measured: "The system cannot find the file specified." / "...path specified."; Go's Unix text "no such file or directory"). A directory as FZF_DEFAULT_OPTS_FILE gives .NET's message, where fzf says `read .: Incorrect function.` - rare, left as is.
- Compared snip fuzzy with fzf byte for byte on 17 command lines (Fzf.md's table, errors, --version): all equal. Two gaps found and filed: `--algo` is unknown to Snip.Fzf.Options (BL-162), and Snip.Console writes the console code page, not UTF-8, so `snip fuzzy --help` on a Windows pipe prints `?` for fzf's box characters (BL-164; FzfCommand writes the exact text, as FzfCommandTests checks).
- Platform check: tests use in-memory readers/writers; the disk test asserts only that an error is reported, not its text. The help text is static in fzf. CI on Linux/macOS is left to the shift's CI watch.
- Measure-CodeQuality.ps1 -Library Snip.Fzf.UnitLibrary,Snip.Fzf.Options.UnitLibrary: 0 failing members.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: b4082b09 ec76ef0b 65925752 d4d24eba 293a5564 a0de1409.
- 2026-12-17: Doing -> Done. snip fuzzy -f runs fzf's filter mode with fzf 0.76.0's output, errors, --help and --version
