---
id: BL-912
title: Keep the themes bat keeps when snip view cache --build meets a bad one
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Bat/Snip.Bat.UnitLibrary/UserFiles, Original/Bat/Snip.Bat.UnitLibrary/Cache/CustomAssetsBuilder.cs, Original/Bat/Snip.Bat.UnitTests/UserFiles, Original/Bat/Snip.Bat.UnitTests/Cache/CustomAssetsBuildTests.cs, Conformance/Bat/Snip.Conformance.Bat.IntegrationTests/BatCacheDifferentialTests.cs, Documentation/Planning/Decisions/ADR-0355-snip-view-keeps-custom-syntaxes-and-themes-in-one-checked-file-of-its-own.md, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-912 — Keep the themes bat keeps when snip view cache --build meets a bad one

## Goal

`snip view cache --build` with a theme file it cannot read keeps the themes that bat 0.27.0 would keep, and the test of it gives the same result every time.

## Context

On GitHub's Linux runner the rows `a bad theme` and `a bad theme, blank` of `BatCacheDifferentialTests.Steps_MatchBat` failed in Integration runs 51603428919 (41447085) and 51624603237 (36c9d09e), and passed in 51599868229, whose files are the same as 41447085's. The folder holds `a.tmTheme`, which is good, and `b.tmTheme`, which is not; snip lists the theme of `a`, bat does not. Likely cause, not confirmed: bat reads the folder in the order the disk gives and stops at the first bad file, and that order differs from one ext4 file system to the next; snip sorts the names (`SourceFileSearch`).

## Acceptance criteria

- [x] Notes say what bat does, measured with the bad file first and last in the disk's own order.
- [x] snip follows it, or sorts on purpose with the reason in `KnownDifferences.txt`; syntaxes are looked at too.
- [x] Both rows give the same result whatever order the disk gives: shown on two file systems or two orders in Linux.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the changed libraries.

## Notes

- Measured with the pinned Linux bat 0.27.0 on tmpfs, which lists the newest file first, and on overlayfs, which lists by hash; `ls -U` gave the raw order.
  bat reads **themes** in the raw order and stops at the first bad one: bad last keeps all the others, bad in the middle keeps those before it, and bad
  first keeps none. It exits 0 and writes the cache in each case, so a bad theme listed first replaces a good cache with one without custom themes. Of two
  themes of one name in two folders, the one listed last is kept.
- bat reads **syntaxes** in order of name on both: of two bad ones it always names the first by name, and it fails without writing. Snip did that already.
- Snip sorted the themes too, which was the difference. It now reads them in the order the disk gives (ADR-0355 says so).
- After the change, on tmpfs, overlayfs and ext4, five creation orders of two good themes and a bad one, a bad theme added over a good cache, and two themes
  of one name gave the same output from snip and bat. All 14 rows of `BatCacheDifferentialTests` passed three times on each. Two rows are new: a bad
  theme made before a good one, and two themes of one name. Only the wording of a YAML error differs, noted in `KnownDifferences.txt`.
- `touches` widened: `CustomAssetsBuilder.cs` chooses the order, its tests pin it, and ADR-0355 describes it. No other task in Doing names them; `KnownDifferences.txt` is a shared list.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 44dd5d37 d83f48a7 d66a4521 8374a2f7.
- 2026-12-24: Doing -> Done. snip view cache --build reads themes in the order the disk gives, as bat does, so a bad theme leaves out the same ones.
