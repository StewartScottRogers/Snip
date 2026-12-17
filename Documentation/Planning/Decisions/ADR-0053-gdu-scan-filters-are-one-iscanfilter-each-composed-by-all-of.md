# ADR-0053 — gdu's scan filters are one IScanFilter each, composed by an all-of filter

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-084)

## Context

gdu 6.0.0 decides at scan time which directories to walk (`ShouldDirBeIgnored`: `--ignore-dirs`,
`--ignore-dirs-pattern`, `--ignore-from`, `--ignore-from-gitignore`, `--no-hidden`) and which
files to count (`resolveFile`: `--type`, `--exclude-type`, the time filter and `--min-size`, the
size and time judged after a symlink is followed). ADR-0043 gave `Snip.Gdu.Scanner` the
`IScanFilter` seam for exactly these two questions. gdu's own code (MIT) is in
`internal/common/ignore.go`, `internal/common/gitignore.go`, `internal/ignore/pattern.go` and
`internal/timefilter/timefilter.go` at v6.0.0.

## Decision

- Each option group is one `IScanFilter` in `Snip.Gdu.Scanner.UnitLibrary/Filters`, one file
  each: `IgnoredDirectoryPathsFilter`, `IgnoredDirectoryPatternFilter` (the three pattern
  sources combined into one anchored expression, as gdu's `IgnorePattern`), `HiddenDirectoryFilter`,
  `FileTypeFilter` (`--type` wins over `--exclude-type`, as gdu), `FileTimeFilter` and
  `MinimumSizeFilter`. `AllOfScanFilter` keeps an entry only when every filter keeps it; the
  command composes the filters its options ask for.
- A bad value throws `ScanFilterException` carrying gdu's text after `Error: `; a missing
  ignore file gives Go's `open <path>: <reason>`, worded per platform by a flag, as `GoErrorText`.
- `.gitignore` lines are translated to one regular expression each, as gdu's
  `TranslateGitignorePattern`; gdu's tail matching is only a faster way to match the same
  patterns, so it is not ported. `Shared/Ignore` is not used: gdu's translation differs from git's.
- Patterns compile with .NET's `Regex`, anchored with `\z` (Go's `$` does not match before a
  final newline). RE2's exact syntax and error texts are left to BL-130.
- "Now" and the local time zone are parameters, so tests pin gdu's measured answers.

## Consequences

- The filters only decide; sizes of directories emptied by filtering, and `--min-size` leaving
  out directories without a kept file, are totals or report work (BL-129).
