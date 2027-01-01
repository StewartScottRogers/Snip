---
id: BL-1053
title: Fix the csvclean faults Snippy found, and zero bytes dropped by csvcut and csvformat
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Csvkit]
requirement: none
created: 2027-01-01
completed: 2027-01-01
---
# BL-1053 — Fix the csvclean faults Snippy found, and zero bytes dropped by csvcut and csvformat

## Goal

`snip csv csvclean`, `csvcut` and `csvformat` answer as csvkit 2.2.0 does for the cases below.

## Context

Snippy's bug message of 2027-01-01, seen with preview.6 on Windows, not compared with csvkit there. `wrapped.csv` is
`"id,note,n\n1,call\nback,2\n3,ok,4\n"`, `h.csv` is `"title\na,b\n1,2\n"`.

1. `csvclean --join-short-rows --length-mismatch wrapped.csv` (also `-a`) prints `ValueError: list.remove(x): x not in
   list`, exit 1.
2. `csvclean --join-short-rows wrapped.csv` prints the row `1,call` and then the joined row as well.
3. `csvclean -H --length-mismatch h.csv` answers as without `-H`.
4. `csvcut` and `csvformat` drop zero bytes from values without a word.

csvkit has no release binary. Its 2.2.0 source (licence recorded) is the reference; measure a pinned
`csvkit==2.2.0` in a virtual environment under the task's scratch folder where Python is available. Where csvkit does the
same, that is the behaviour to keep (ADR-0002): record it and tell Snippy.

## Acceptance criteria

- [x] For each of the four, Notes record what csvkit 2.2.0 answers and how that was found.
- [x] A test pins each of the four to csvkit 2.2.0's answer.
- [x] `dotnet build -warnaserror` is clean and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) are green.

## Notes

- 2027-01-01: merged into `work/dark-factory`; every Windows and Linux job of its CI and Integration runs passed (macOS guard hooks were cancelled, never run).
All four are what csvkit 2.2.0 does, so no production code changed (ADR-0002). Measured by running a pip-installed
`csvkit==2.2.0` (agate 1.14.2, CPython 3.15.3, Windows) in a virtual environment in the task's scratch folder, and
read in its source. Snippy still has to be told.

1. `--join-short-rows` with `--length-mismatch` (or `-a`) on `wrapped.csv`: csvkit writes `id,note,n` and `1,call`, then
   `ValueError: list.remove(x): x not in list`, exit 1. `cleanup.py` removes the errors of the joined rows before the
   current row's error has been added.
2. `--join-short-rows` on `wrapped.csv`: csvkit writes `1,call` and then the joined row, exit 0. Its generator yields the
   first short row before it has seen the next. `--omit-error-rows` leaves the first one out.
3. `-H --length-mismatch` on `h.csv`: csvkit answers as without `-H`, exit 1. `RowChecker` always takes the first row as
   the header.
4. Zero bytes: csvkit drops them too, from a named file, in the reader (`LazyFile.__next__`, `cli.py` line 64), which every
   csv tool that opens a file shares; `csvcut`, `csvformat`, `csvgrep`, `csvjson`, `csvlook`, `csvsort`, `csvstack` and
   `csvclean` were each run on such a file and all dropped them. From standard input csvkit keeps them (`cli.py` line
   277). Snip does both already: `CsvkitInputFile` (ADR-0091).

Not run on this computer: the whole-solution build and fast tests, because Microsoft Defender quarantines
`Snip.Csvkit.Sqlite.UnitLibrary.dll` (BL-1045). CI run 53128117817 on a6ab50b6 then built and ran the fast tests green on Windows, Linux and macOS.

## Log

- 2027-01-01: Created.
- 2027-01-01: Backlog -> Doing. Criteria at claim: 3b6b1c2a 856fcf98 1fd5de8c.
- 2027-01-01: Doing -> Done. All four answers are csvkit 2.2.0's own, now pinned by tests; merged.
