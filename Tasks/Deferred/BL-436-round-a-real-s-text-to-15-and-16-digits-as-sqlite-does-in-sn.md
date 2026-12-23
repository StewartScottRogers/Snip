---
id: BL-436
title: Round a REAL's text to 15 and 16 digits as SQLite does in Snip.Csvkit.Sql
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Storage/SqlRealText.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Functions/Scalar/SqlDecimalDigits.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Storage/SqlRealTextTests.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Functions/Scalar/PrintfFunctionTests.cs]
requirement: none
created: 2026-12-21
completed:
---
# BL-436 — Round a REAL's text to 15 and 16 digits as SQLite does in Snip.Csvkit.Sql

## Goal

A REAL written as text with 15 significant digits (CAST, `||`, results) or by `printf('%.16g')` ends in the digit SQLite 3.50.4 writes.

## Context

Found by BL-319 comparing random calls with the sqlite3 3.50.4 shell: about 1 in 20,000 REALs differs in its last digit. The shell writes `2451544.67450231481` as `2451544.67450232` where `SqlRealText.Format` writes `2451544.67450231` (`julianday('04:11:17')`), and `printf('%.16g', 2440625.130219907407)` is `2440625.130219908` where `SqlPrintf` writes `2440625.130219907`. It looks as if SQLite rounds to 17 digits first and then again; measure that before relying on it. ADR-0167 records how `SqlDecimalDigits` reads digits today and that such rounding was not known; update it with what is measured. Oracle: the 3.50.4 shell (Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/CLAUDE.md); no SQLite source is read.

## Acceptance criteria

- [ ] Unit tests pin the two values above, and at least ten more the shell rounds this way, with the shell's text.
- [ ] A comparison of at least 100,000 random REALs with the 3.50.4 shell, `CAST(x AS TEXT)` and `printf('%.16g', x)`, is recorded under Notes with its count of differences.
- [ ] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

`strftime('%J')` and `julianday()` show the difference; the REAL itself is the same.

## Log

- 2026-12-21: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
