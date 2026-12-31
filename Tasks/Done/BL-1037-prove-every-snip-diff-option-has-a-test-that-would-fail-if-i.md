---
id: BL-1037
title: Prove every snip diff option has a test that would fail if it did nothing
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-1036]
touches: [Original/Diff, Conformance/Diff, Documentation/Planning/Decisions/ADR-0591-snip-diff-chooses-hunks-by-rules-measured-from-the-pinned-diff.md]
requirement: none
created: 2026-12-31
completed: 2026-12-31
---
# BL-1037 — Prove every snip diff option has a test that would fail if it did nothing

## Goal

Every option `snip diff` takes has a test that fails when the option does nothing, with full coverage and a comparison with GNU diff.

## Context

Stage 'test' of CLAUDE.md, 'New commands go one at a time'. BL-1036's SCOPE.md lists the options.

## Acceptance criteria

- [x] For each option in SCOPE.md marked as taken, a test is named whose expected bytes differ from the output without the option.
- [x] Each option that changes output has a differential case against the pinned `diff`.
- [x] `Snip.Diff` and `Snip.Diff.Comparison` are at 100% line and branch coverage, and the fast tests pass.

## Notes

- `touches` widened by ADR-0591 (no other task in Doing names it): the `-d` rule there was wrong.
- Method: a temporary switch made one option at a time be accepted and do nothing (for `-c`/`-u` also with only the number
  dropped), and the unit and differential tests ran once per option. The switch was removed. Every option then had a failing
  unit test but `--no-ignore-file-name-case` and `-d`, and a failing differential case but `--binary`; `--horizon-lines`
  failed only on its value's refusal. Tests were added for the four and seen to fail with the option disabled.
- Bug found and fixed: `-d` still left out lines the other file lacks, and about one in five small random pairs differed
  from `diff -d`. With nothing left out, none of 624 random pairs differed.
- `SCOPE.md` lacked the row for `-f`, `--forward-ed`, which is taken; added.

Option, then a test method of `Snip.Diff.UnitTests` and one of `Snip.Conformance.Diff.IntegrationTests` that fail when it does
nothing:

| Option | Unit test | Differential |
|---|---|---|
| `--normal` | `TheCFunctionOptionAlone_AsksForTheContextFormat` | `ContextAndHeadings_MatchDiff` |
| `-q` | `BriefAndIdentical_SayEachPair` | `Directories_MatchDiff` |
| `-s` | `IgnoredDifferences_LeaveTheFilesIdentical` | `IgnoredDifferences_MatchDiff` |
| `-c`, `-C NUM` | `Context_ShowsEachSidesLinesMarked` | `ContextAndHeadings_MatchDiff` |
| `-u`, `-U NUM` | `Unified_ShowsTheLongestContextAsked` | `ContextOptions_MatchDiff` |
| `-e` | `Scripts_AreWrittenForAnEditor` | `Scripts_MatchDiff` |
| `-f` | `Scripts_NameRangesOfLines` | `Scripts_MatchDiff` |
| `-n` | `Scripts_NameRangesOfLines` | `Scripts_MatchDiff` |
| `-y` | `Lines_AreWrittenSideBySide` | `Options_MatchDiff` (side by side) |
| `-W` | `ALine_IsCutToItsColumn` | `Widths_MatchDiff` |
| `--left-column` | `CommonLines_CanBeLeftOutOrWrittenOnce` | `Options_MatchDiff` (side by side) |
| `--suppress-common-lines` | `CommonLines_CanBeLeftOutOrWrittenOnce` | `Options_MatchDiff` (side by side) |
| `-p` | `TheCFunctionOptionAlone_AsksForTheContextFormat` | `ContextAndHeadings_MatchDiff` |
| `-F` | `Headings_AreTheLastMatchingLineBeforeEachHunk` | `ContextAndHeadings_MatchDiff` |
| `--label`, `-L` | `Labels_StandForNamesInLinesAndHeaders` | `Directories_MatchDiff` |
| `-t` | `TabsCanBeExpandedOrLinedUp` | `WrittenLines_MatchDiff` |
| `-T` | `InitialTabs_FollowAUnifiedMarkAndStandForItsSpace` | `WrittenLines_MatchDiff` |
| `--tabsize` | `TabsCanBeExpandedOrLinedUp` | `WrittenLines_MatchDiff` |
| `--suppress-blank-empty` | `NoWhiteSpaceGoesBeforeAnEmptyLine_WhenThatIsAsked` | `WrittenLines_MatchDiff` |
| `-r` | `Recursive_HeadsEachDifferenceWithTheOptions` | `Directories_MatchDiff` |
| `-N` | `NewFile_ComparesWhatIsMissingAsEmpty` | `DirectoryOperands_MatchDiff` |
| `--unidirectional-new-file`, `-P` | `UnidirectionalNewFile_TakesOnlyTheFirstSideAsEmpty` | `DirectoryOperands_MatchDiff` |
| `--ignore-file-name-case` | `IgnoredFileNameCase_PairsAndOrdersNamesInSmallLetters` | `DirectoryOptions_MatchDiff` |
| `--no-ignore-file-name-case` | `NoIgnoreFileNameCase_TakesBackIgnoreFileNameCase` (new) | `DirectoryOptions_MatchDiff` |
| `-x` | `ExcludedNames_AreNotCompared` | `ExcludePatterns_MatchDiff` |
| `-X` | `ExcludeFileFromStandardInput_IsRead` | `DirectoryOperands_MatchDiff` |
| `-S` | `StartingFile_LeavesOutTheNamesBeforeItAtTheTopOnly` | `DirectoryOptions_MatchDiff` |
| `--from-file` | `FromFile_ComparesItWithEveryOperand` | `OneFileAgainstMany_MatchesDiff` |
| `--to-file` | `FromFile_ComparesItWithEveryOperand` | `OneFileAgainstMany_MatchesDiff` |
| `-i` | `IgnoredDifferences_LeaveTheFilesIdentical` | `IgnoredDifferences_MatchDiff` |
| `-E` | `IgnoredDifferences_LeaveTheFilesIdentical` | `IgnoredDifferences_MatchDiff` |
| `-Z` | `IgnoredDifferences_LeaveTheFilesIdentical` | `IgnoredDifferences_MatchDiff` |
| `-b` | `IgnoredDifferences_LeaveTheFilesIdentical` | `IgnoredDifferences_MatchDiff` |
| `-w` | `IgnoredDifferences_LeaveTheFilesIdentical` | `IgnoredDifferences_MatchDiff` |
| `-B` | `ChangesOfIgnorableLinesAlone_AreNoDifference` | `IgnorableChanges_MatchDiff` |
| `-I` | `ChangesOfIgnorableLinesAlone_AreNoDifference` | `IgnorableChanges_MatchDiff` |
| `-a` | `Text_ComparesBinaryFilesByLines` | `Directories_MatchDiff` |
| `--strip-trailing-cr` | `StripTrailingCr_LeavesACrThatNoNewlineFollows` | `EdgesOfWhatIsIgnored_MatchDiff` |
| `--binary` | `BriefScripts_ReadTheLinesOnWindowsAsItsBuildDoes` | `Binary_MatchesDiff` (new; differs on Windows only) |
| `-D` | `Ifdef_MergesBothFiles` | `Formats_MatchDiff` |
| `--old-group-format`, `--new-group-format` | `AChangedGroupNotGiven_IsTheOldAndThenTheNew` | `Formats_MatchDiff` |
| `--changed-group-format` | `AChangedGroupFormat_IsAlsoTheOldAndNewOnes` | `Formats_MatchDiff` |
| `--unchanged-group-format` | `UnchangedGroups_WriteTheFirstFilesLines` | `Formats_MatchDiff` |
| `--line-format` | `ARunWrittenToAStream_PadsWithoutThatBound` | `Formats_MatchDiff` |
| `--old-line-format`, `--new-line-format` | `DirectivesOfALine` | `Formats_MatchDiff` |
| `--unchanged-line-format` | `LineFormats_WriteNumbersAndContents` | `Formats_MatchDiff` |
| `-d` | `TheMinimalSearchAndTheHorizon_ChangeWhichLinesAreShown` (new) | `OptionsThatChangeWhichLinesAreShown_MatchDiff` (new) |
| `--horizon-lines` | `TheMinimalSearchAndTheHorizon_ChangeWhichLinesAreShown` (new) | `OptionsThatChangeWhichLinesAreShown_MatchDiff` (new) |
| `--color` | `TheNormalFormat_IsColoured` | `Colour_MatchesDiff` |
| `--palette` | `APalette_ChangesTheColours` | `Palettes_MatchDiff` |
| `--help` | `Help_EndsTheReadingAndIsWritten` | `HelpAndVersion_EndAsDiffDoes` (exit code, ADR-0596) |
| `-v` | `Version_EndsTheReadingAndIsWritten` | `HelpAndVersion_EndAsDiffDoes` (exit code, ADR-0596) |
| `-NUM` | `DigitsAreALengthOfContext` | `ContextAndHeadings_MatchDiff` |
| `--` | `AfterTwoDashes_ADashedNameIsAnOperand` | `OperandsAndRefusals_MatchDiff` |
| `-` | `Dash_IsStandardInput` | `StandardInput_MatchesDiff` |

## Log

- 2026-12-31: Created.
- 2026-12-31: Backlog -> Doing. Criteria at claim: a32d40e0 f1e1a6f8 ce1230a3.
- 2026-12-31: Doing -> Done. Every snip diff option has a unit test and a differential case that fail when it does nothing; -d now matches diff -d.
