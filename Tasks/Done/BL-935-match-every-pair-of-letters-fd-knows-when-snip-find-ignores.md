---
id: BL-935
title: Match every pair of letters fd knows when snip find ignores case
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-899]
touches: [Shared/RustRegex/Snip.RustRegex.UnitLibrary/CaseFolding.cs, Shared/RustRegex/Snip.RustRegex.UnitLibrary/CaseFoldingRewriter.cs, Shared/RustRegex/Snip.RustRegex.UnitTests, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests, Original/Fd/Snip.Fd.Filters.UnitLibrary/NamePattern.cs, Original/Fd/Snip.Fd.Filters.UnitLibrary/ExtensionFilter.cs, Original/Fd/Snip.Fd.Filters.UnitTests, Shared/RustRegex/Snip.RustRegex.UnitLibrary/ClassSubtraction.cs, Shared/RustRegex/Snip.RustRegex.UnitLibrary/CLAUDE.md, Original/Fd/Snip.Fd.Filters.UnitLibrary/CLAUDE.md, Conformance/Fd/Snip.Conformance.Fd.IntegrationTests/FdCaseFoldingDifferentialTests.cs, Documentation/Planning/Decisions/ADR-0501-snip-find-ignores-case-with-the-table-of-letters-snip-search-has.md, Documentation/Planning/Decisions/ADR-0034-snip-search-reads-pcre2-patterns-with-dotnets-regex.md, Documentation/Planning/Decisions/README.md, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-24
completed: 2026-12-27
---
# BL-935 — Match every pair of letters fd knows when snip find ignores case

## Goal

`snip find` finds the names fd 10.5.2 finds when case is ignored.

## Context

Found in BL-899. With smart case, `snip find s` does not find `bſ`, which fd finds; nor `σ` the name `dς`, `µ` the name `jμ`, `(?i)Σ` the name `dς`,
or `-e s` the name `b.ſ`. `(?i)^\w\p{Lu}$` can find names that end in a letter without an uppercase form. Also `ⅰ|s` ignores case in fd and `Ⅰ|s` heeds it.
`NamePattern` uses `RegexOptions.IgnoreCase`, which leaves out 50 pairs (ADR-0034), and `ExtensionFilter` uses `OrdinalIgnoreCase`.

`snip search` has a table of its own for this, `CaseFolding`, and `CaseFoldingRewriter`, which applies it to an expression. A port cannot use
another's code, so move both to `Shared/RustRegex`, with what they need of `PatternAtomReader`; BL-910 moves that too, so do one after the other.
Measure fd itself, on Linux too: its regex crate may be of another version than rg's, and names on a disk can be normalised.

## Acceptance criteria

- [x] The names above are found as fd finds them, in unit tests and in a differential test that runs the built snip.
- [x] `snip search` still passes its tests, with the table in `Shared/RustRegex`.
- [x] The changed libraries meet the quality gates (Measure-CodeQuality.ps1).

## Notes

- Touches widened: `ClassSubtraction` moves with the rewriter, which needs it; the rest are documents and one new differential test file. BL-931 holds
  `Conformance/Fd` while this runs; the new file is one it does not change.
- `PatternAtomReader` was shared already (`Snip.DotNetRegex`).
- fd 10.5.2 and `snip find`, on Windows and on Linux, found the same names for each of the 2,949 letters tried as a pattern. Also folded: pairs past U+FFFF outside a class.
- A class that names a letter past U+FFFF keeps its case: one line in `KnownDifferences.txt`.

## Log

- 2026-12-24: Created.
- 2026-12-27: Backlog -> Doing. Criteria at claim: 9885ba80 b79267b9 db405df1.
- 2026-12-27: Doing -> Done. snip find ignores case with the table snip search has, now in Shared/RustRegex (ADR-0501), and finds what fd 10.5.2 finds.
