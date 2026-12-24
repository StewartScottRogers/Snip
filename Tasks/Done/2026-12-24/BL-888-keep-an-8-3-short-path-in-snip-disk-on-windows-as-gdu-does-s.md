---
id: BL-888
title: Keep an 8.3 short path in snip disk on Windows as gdu does, so that ignore patterns match
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Gdu/Snip.Gdu.Scanner.UnitLibrary, Original/Gdu/Snip.Gdu.Scanner.UnitTests, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/Deletion/StoredItemCheck.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/Actions/Deletion, Original/Gdu/Snip.Gdu.Tui.UnitTests/FixtureTree.cs, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduShortPathDifferentialTests.cs, CommandLine/Composition/Snip.Composition.UnitTests/SideEffectAudit/SideEffectCatalogue.cs, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-888 — Keep an 8.3 short path in snip disk on Windows as gdu does, so that ignore patterns match

## Goal

On Windows `snip disk` keeps an 8.3 short path as gdu 6.0.0 does: in the paths it prints, and in the paths `-I`, `-X` and `-i` are compared with.

## Context

Reported by Snippy for 0.1.0-preview.2 (GitHub's Windows runners work in a folder with a short name) and seen again at 7997badd beside the pinned gdu. A folder `shop` holds `src` and `target`, and the current folder is reached by its 8.3 path:

| Command | gdu 6.0.0 | snip |
|---|---|---|
| `-npa -I ".*/target" --depth 2 shop` | leaves `target` out, prints short paths | lists and counts `target`, prints long paths, exit 0 |
| `-npa -i <short path>\shop\target --depth 2 shop` | leaves `target` out | lists and counts it |
| `-npa -i <long path>\shop\target --depth 2 shop` | lists and counts it | leaves it out |

In the long path both agree. Likely cause, from reading: .NET's `Path.GetFullPath` turns a short name into the long one, Go's `filepath.Abs` does not, and the scanner compares the filters with a path made the other way (`Filters/GoPathTwin.cs`). `SystemScanFileSystem.GetFullPath` is where a path is made absolute.

## Acceptance criteria

- [x] A differential test on Windows compares the three rows above, and a short path given as the argument, with gdu: standard output, standard error and exit code. It ends Inconclusive where the disk makes no short names.
- [x] `-X`, a config file's ignore settings, `-o` with `-f`, `--db`, a link's target and the terminal UI's delete are checked with a short path; each difference is fixed or has a task.
- [x] Notes list the other commands of snip that make a path absolute with `Path.GetFullPath` where their upstream keeps the short name (fd's `-a`, for one), each measured, with a task for each real difference.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the changed libraries.

## Notes

- Cause confirmed: `Path.GetFullPath`, `Environment.CurrentDirectory` and `FileSystemInfo.FullName` ask the disk for the long name wherever a path has a `~`,
  in the argument, in the middle of a path and in the working directory. Go's `GetFullPathNameW` does not. Decision and measurements: ADR-0389.
- `touches` widened: `StoredItemCheck` (the terminal UI's delete) relied on .NET's long names to refuse an item whose name is another file's short name
  by now, and has to ask for that itself; `SideEffectCatalogue` lists each native function; the differential test and the ADR are new files.
- `GduShortPathDifferentialTests` runs 58 command lines from a short and a long working directory: 42 of the first 55 differed before the change, none does now.
  They cover `-I`, `-X`, `-G`, `-i`, a config file's `ignore-dirs`, `-o`, `-f`, `--db`, `-r`, `-L` and links with a short target. The files left behind are
  compared too: `-o` replaces the same file by either name and keeps its long one, and an `-o` that names the `--db` file by its other name is refused.
- Also fixed on the way: messages about `-o` had the short name where gdu has the long one, and a scan that gdu stored under a short path was not found.
- The terminal UI's delete is tested on a real disk below a short root (`ShortNameDeletionTests`), not beside gdu: no key that deletes is sent to gdu (ADR-0310).

Other commands of snip that make a path absolute through .NET, measured on Windows beside their pinned upstream with a short working directory and short arguments:

| Command | Result |
|---|---|
| `snip find` | `-a` and `-a -x` differ from fd when the working directory is short: BL-921. A short search path is kept. |
| `snip list` | `--absolute=on` differs from eza: BL-922. `--absolute=follow`, `--hyperlink=always`, `--git-ignore`, `--git`, `--git-repos`, `-R`, `-T`, `-d` agree. |
| `snip search` | The path in a hyperlink differs from rg: BL-923. `--files`, `-l` and ignore files agree. |
| `snip view` | `--map-syntax` with a short name differs from bat: BL-924. The header and `--file-name` agree. |
| `snip json` | `get_search_list` differs from jq: BL-925. `import`, its error and `input_filename` agree. |
| `snip data` | `FILENAME` and the error for a missing file agree with Miller. |
| `snip fuzzy` | Not measured: fzf walks only when its input is a terminal. `FzfRootAncestry` uses the path to compare directories, never to print one. |
| `snip duplicates` | Makes no path absolute. |
| `snip csv` | Not measured: csvkit has no binary here. `in2csv --write-sheets` starts from `Environment.CurrentDirectory`, and the SQLite writer opens its file by `FullName`. |

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 280ac6e3 0aad568c 04d0d2e2 8374a2f7.
- 2026-12-24: Doing -> Done. snip disk keeps 8.3 short paths as gdu 6.0.0 does; 58 differential cases agree on Windows
