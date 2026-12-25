---
id: BL-904
title: Tell a file whose name ends in a dot or space from its neighbour in snip duplicates on Windows
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Duff/Snip.Duff.UnitLibrary, Original/Duff/Snip.Duff.UnitTests, Hosts/Api/Snip.Api.UnitTests/SnipClientExactFileNameTests.cs, Hosts/Mcp/Snip.Mcp.UnitTests/SnipToolCatalogueExactFileNameTests.cs, Documentation/Planning/Decisions/ADR-0382-snip-duplicates-drops-one-cr-before-lf-from-names-on-windows.md]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-904 — Tell a file whose name ends in a dot or space from its neighbour in snip duplicates on Windows

## Goal

`snip duplicates` on Windows never reads one file in place of another whose name differs only by dots or spaces at its end.

## Context

Measured in BL-886: a folder holds `a` and `a.` (made with a `\\?\` path, as WSL and Git can) with different text. `snip duplicates -r` on the folder, and `snip find | snip duplicates`, report `a` and `a.` as duplicates of each other, because Windows drops the dot and both names open `a`. With `-e` a script would then delete a file that has no copy. duff has no Windows build; on Linux it reads both files.

`DiskDuffFileSystem` opens names as given. A path that starts with `\\?\` is taken as it is written. A name typed by a user, such as `a.csv.` for `a.csv`, works today and may keep working only when no file has that exact name.

## Acceptance criteria

- [x] A unit test on Windows makes `a` and `a.` with different text and finds no cluster with `-r` and with both names given; one with the same text finds both.
- [x] The same holds for a name that ends in a space.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for Snip.Duff.UnitLibrary.

## Notes

- 2026-12-24: raised to High, because a wrong cluster can lead somebody to delete a file that has no copy.
- 2026-12-24: `WindowsExactPath` writes each path behind `\\?\`, and every disk call of `DiskDuffFileSystem` uses it. ADR-0382 has the rules. `touches` widened to the two Duff projects and one test file each for the API and the MCP server; no other task in Doing names them.
- 2026-12-24: a name that no file has, such as `a.csv.`, is now reported as not there instead of read as `a.csv`: a list that still names a file that is gone would otherwise report `a.csv` as its own copy.
- 2026-12-24: found and fixed on the way: `a` and its stream `a:s` counted as copies unread when their sizes agreed; `C:/` was walked as the drive's current directory, and `-r C:` opened `C:/name` for `C:name`.
- 2026-12-24: not measured: folders with case-sensitive names (needs administrator rights). An 8.3 short name reads its own file, and `-p` drops it beside the long name.
- 2026-12-24: the other commands compared with their pinned upstreams: BL-915 (find), BL-916 (search), BL-917 (list), BL-918 (disk). `snip view` opens the same files as bat.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 065422de c21eee46 ff8c0f68.
- 2026-12-24: Doing -> Done. snip duplicates on Windows opens the file of exactly the name given, so a. and a are never taken for each other.
