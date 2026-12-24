---
id: BL-854
title: Refuse an ignore pattern that is not UTF-8 and word an ignore file's errors as gdu does in snip disk
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Shared/GoRegex/Snip.GoRegex.UnitLibrary, Shared/GoRegex/Snip.GoRegex.UnitTests, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/Filters, Original/Gdu/Snip.Gdu.Scanner.UnitTests/Filters, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduIgnoreFileDifferentialTests.cs]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-854 — Refuse an ignore pattern that is not UTF-8 and word an ignore file's errors as gdu does in snip disk

## Goal

`snip disk` refuses an ignore pattern that is not UTF-8 with gdu 6.0.0's error, and quotes and words the other errors of an `-X` or `-G` file as gdu does.

## Context

Found by BL-671, measured with gdu 6.0.0 on Windows and on Linux.

- A line `a\xffb` in an `-X` file ends gdu with ``Error: invalid pattern "a\xffb" on line 1 of F: error parsing regexp: invalid UTF-8: `REST` ``, exit 1, where REST is the pattern from the first bad byte on (the byte written as it is). snip accepts the pattern. With `-G` the rest ends in `)$`. An error before the byte comes first: `[z-a]\xff` gives the range, `(\xff` the byte and not the missing parenthesis, `)\xff` the parenthesis with the whole pattern, `[[:\xff:]]` the class name. `\p{\xff}` and `(?P<\xff>a)` quote the name alone.
- `IgnoreFileLines` already keeps such a byte as a lone surrogate (`PathBytes`, ADR-0297), so `Snip.GoRegex` can refuse a lone surrogate where Go's `nextRune` and `checkUTF8` refuse the byte. That library is Miller's too: Go refuses the byte for both.
- `IgnoredDirectoryPatternFilter.GoQuote` leaves control characters as they are; gdu's `%q` writes `"a\x01\t("`. `GoQuotedText` in `Snip.Gdu.Report` already does that.
- `IgnoreFileLines.OpenFailure` gives .NET's own message, with the full path in it, for a name Windows refuses (`-X "a<b"`), where gdu gives `open a<b: The filename, directory name, or volume label syntax is incorrect.` `GduTruncatedFile` already words that.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: rare input, and otherwise only the words of an error differ. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- `GduIgnoreFileDifferentialTests` compares each pattern named above, with `-X` and with `-G`, and passes on Windows and on Linux.
- Unit tests of `Snip.GoRegex` pin the message for a bad byte in a literal, a class, a group name, a flag group and `\Q...\E`.
- A unit test pins gdu's text for `-X "a<b"` on Windows, without the full path.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): rare input, and otherwise only the words of an error differ.
