# ADR-0448: snip fuzzy composes and decomposes its query with its own Unicode 15 tables

- Status: Accepted
- Date: 2026-12-25
- Decided by Claude under Stewart's delegation (BL-894)

## Context

fzf 0.76.0 turns a query into NFC and, when a term does not match, tries the term's NFD form (`toNFC` and `nfdAlt` in `src/pattern.go`);
the lines are never normalised. ADR-0046 translated that with .NET's `string.Normalize`. `snip` and `snip-mcp` run with
`InvariantGlobalization`, under which `string.Normalize` returns its input, so the built command found no decomposed letter while
the unit tests, which run without it, passed. `string.Normalize` also throws on an unpaired surrogate, and follows the Unicode
version of the computer. fzf's `golang.org/x/text` v0.28.0 has Unicode 15.0.0.

## Decision

- **`UnicodeNormalization` in `Snip.Fzf.Query` does both forms itself**, with data that `Update-UnicodeNormalizationData.ps1` generates from
  the Unicode Character Database 15.0.0. Turning `InvariantGlobalization` off was refused: it changes every command and needs ICU on Linux.
- **A run of more than 30 marks gives no alternative.** x/text breaks such a run up with U+034F, so fzf sees a query in neither form.
  This also bounds the work of putting marks in order.
- **A text of ASCII characters only is not scanned for a pattern with another character**, as in fzf's `asciiFuzzyIndex`: the second try
  would otherwise make an accented query slower on a plain list.
- The tables are read when the first query with a character outside ASCII comes, so other queries do not pay for them.

## Consequences

- All 19,074 rows of Unicode 15.0.0's `NormalizationTest.txt` give the listed forms, and no character outside its first part changes.
- When fzf moves to an x/text with a newer Unicode version, the script's version and sums change and the data is generated again.
- What depends on globalisation has to be checked on the built `snip`: the unit tests cannot show it. `FzfDifferentialTests` does.
