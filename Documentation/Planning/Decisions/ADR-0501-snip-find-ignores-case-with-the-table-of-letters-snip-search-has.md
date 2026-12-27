# ADR-0501: snip find ignores case with the table of letters snip search has

- **Status:** Accepted
- **Date:** 2026-12-27
- **Decided by:** Claude under Stewart's delegation (BL-935)

## Context

`snip find` ignored case with `RegexOptions.IgnoreCase` and `OrdinalIgnoreCase`, which leave out 50 pairs of letters that fd 10.5.2 finds for one
another (`s` and `ſ`, `σ` and `ς`), and every pair past U+FFFF. `snip search` has a table of them for rg 16.0.0 (ADR-0034), and a port cannot use
another's code.

fd 10.5.2 was measured on Windows and on Linux: each of the table's 2,938 letters, and those Unicode 17 adds, as a pattern of its own among names
with all of them. `snip find` with the table found the same names for every one, so fd's regex crate folds as rg's does.

## Decision

- **`CaseFolding`, `CaseFoldingRewriter` and `ClassSubtraction` move to `Shared/RustRegex`.**
- **`NamePattern` writes all forms of each letter into the translated expression** and compiles it without `IgnoreCase`. The translation is parsed
  first, so that the offset of an error is still one in the translation.
- **A letter past U+FFFF outside a class is folded too**, for `snip find` only (`foldsPairs`): its forms share their high surrogate. `snip search`
  puts stand-ins of its own for such letters, and is left as it was.
- **`ExtensionFilter` folds both the extensions and the name** and compares them ordinally.
- **Globs are left as they were.** A differential case for `-g` with `-i` agrees with fd.

## Consequences

- A class that names a letter past U+FFFF, such as `[𐐀]`, still keeps its case (`KnownDifferences.txt`).
