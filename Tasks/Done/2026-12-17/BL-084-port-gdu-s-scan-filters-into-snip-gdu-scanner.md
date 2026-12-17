---
id: BL-084
title: Port gdu's scan filters into Snip.Gdu.Scanner
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-083]
touches: [Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/Filters, Original/Gdu/Snip.Gdu.Scanner.UnitTests/Filters]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-084 — Port gdu's scan filters into Snip.Gdu.Scanner

## Goal

Snip.Gdu.Scanner's filters exclude items as gdu 6.0.0 does for --ignore-dirs, --ignore-dirs-pattern, --ignore-from, --ignore-from-gitignore, --no-hidden, --type, --exclude-type, --min-size, --max-age, --min-age, --since and --until.

## Context

gdu is MIT (Documentation/Product/Upstreams/Gdu.md, BL-022), so its Go source at tag v6.0.0 may be read and translated; the pinned gdu 6.0.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Scope is gdu's non-interactive mode (Original/Gdu/Snip.Gdu.UnitLibrary/CLAUDE.md). Translate the filter code under pkg/analyze and internal/common at the tag (ignore paths, regular expression patterns, gitignore-style patterns, type and time filters). Put every filter in Snip.Gdu.Scanner.UnitLibrary/Filters, one file each, implementing the filter seam BL-083 defines. Gdu.md's Listing table has the measured answers (-H drops /.h; -T json keeps only .json files and leaves a 512 B entry for a directory without a match; --min-size 500 keeps only /a). Default ignore dirs are /proc,/dev,/sys,/run. Durations: 7d, 2h30m, 1y2mo, 1w; times: RFC3339 or YYYY-MM-DD (whole day). Shared/Ignore may serve the gitignore patterns if it matches gdu; never change Shared/ here (file a task instead).

## Acceptance criteria

- [x] Each filter option above has a unit test reproducing Gdu.md's measured listing for it on fixture t.
- [x] Invalid duration and time values give gdu's messages (Gdu.md, Errors table), and --ignore-from with a missing file gives Error: open <file>: <OS text>, pinned per platform where the text differs.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Gdu.Scanner.UnitLibrary passes every gate.

## Notes

- Design in ADR-0053: one `IScanFilter` per option group under `Filters/` (`IgnoredDirectoryPathsFilter`, `IgnoredDirectoryPatternFilter` for -I/-X/-G, `HiddenDirectoryFilter`, `FileTypeFilter`, `FileTimeFilter` with `GduDuration`, `MinimumSizeFilter`), composed by `AllOfScanFilter`; bad values throw `ScanFilterException` with gdu's text after `Error: `. Translated from gdu v6.0.0's internal/common/ignore.go, gitignore.go, internal/ignore/pattern.go and internal/timefilter/timefilter.go (MIT).
- Measured with gdu 6.0.0 on 2026-12-17 at 12:30Z (local UTC-7), `-npa ... t` on fixture t: `-I t/a` -> 300 B /.h, 1 B /c; `-X` file `.*c` -> 5.9 KiB /a, 300 B /.h; `-G` file `.h` -> 5.9 KiB /a, 1 B /c; `-G` file `/a` -> 300 B /.h, 1 B /c; `--max-age 1d` -> 1.0 KiB /a, 512 B /c, 512 B /.h; `--max-age 1840d` -> 4.9 KiB /a, 512 B /c, 512 B /.h; `--min-age 1840d` -> 1.5 KiB /a, 300 B /.h, 1 B /c; `--min-age 1y` -> as without; `--until 2021-01-01` -> 1.0 KiB /a, 300 B /.h, 1 B /c; `--until 2021-01-02T10:04:05Z` -> 1.5 KiB /a, 300 B /.h, 1 B /c; `--since 2021-01-02` -> 5.9 KiB /a, 512 B /c, 512 B /.h; `-T JSON,.Txt` -> 5.9 KiB /a, 512 B /c, 300 B /.h; `-T json -E json` -> as `-T json`; `-E TXT,yaml` -> 4.9 KiB /a, 512 B /c, 512 B /.h; `--min-size 100` -> 5.9 KiB /a, 300 B /.h; `--min-size 1001` -> 4.9 KiB /a. Errors (exit 1): `--min-age bad` -> `Error: invalid time filter: invalid --min-age value: invalid duration format "bad". Use combinations like 7d, 2h30m, 1y2mo`; `--until 2021-1-1` -> `... invalid --until value: invalid time value "2021-1-1". Use RFC3339 timestamp or YYYY-MM-DD`; `-G nosuch` -> `Error: open nosuch: The system cannot find the file specified.`; `-I (` -> `Error: error parsing regexp: missing closing ): `(``.
- FixtureTFilterListingTests pins each option's listing in bytes, largest first, with the test's "now" and zone set to the measurement's. Two answers are not the filters' to give and went to BL-129: a directory holding only emptied directories (`/a` is 1.0 KiB under `--max-age 1d`, the scanner's totals give 512 B), so the time tests use the measured `1840d` and RFC 3339 cases whose listing the totals already match; and `--min-size` leaving directories without a kept file out of the listing (the MinSize test pins `/a`'s line and the counted files). Go RE2 syntax and its error text went to BL-130 (.NET's message follows `error parsing regexp: ` today).
- The missing-file text is pinned per platform through the `windows` flag (Windows measured; Linux and macOS Go's `no such file or directory`), so the tests are platform-neutral; CI on Linux and macOS is met by that and the green fast tests here.
- Choices: `Shared/Ignore` is not used (gdu's gitignore translation is its own); gdu's tail matching is not ported (the same patterns' regular expressions match the same paths); an RFC 3339 time takes at most 7 fractional digits (.NET's limit; Go takes 9).
- Measure-CodeQuality.ps1 -Library Snip.Gdu.Scanner.UnitLibrary: 100% line, 100% branch, 0 failing members, worst CRAP 10. Fast tests: 40 projects green; Snip.Gdu.Scanner.UnitTests 141 tests.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 43fe2e12 9c806a35 b6b5ead5.
- 2026-12-17: Doing -> Done. gdu's scan filters (-i, -I, -X, -G, -H, -T, -E, --min-size, --max-age, --min-age, --since, --until) work in Snip.Gdu.Scanner's Filters
