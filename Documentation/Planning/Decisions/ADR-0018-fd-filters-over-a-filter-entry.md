# ADR-0018 — fd's entry filters judge a described entry, with regular expressions on the non-backtracking engine

- **Status:** Accepted
- **Date:** 2026-12-16
- **Decided by:** Claude under Stewart's delegation (BL-007)

## Context

`Snip.Fd.Filters` ports fd 10.5.2's pattern, `-e`, `-t`, `-S`, `--changed-within` and
`--changed-before` filters. fd's regular expressions are Rust's, which have no look-around or
backreferences and run in linear time; .NET's default engine backtracks. The filters also need
each entry's kind, length, modification time and whether it is executable or empty, which
`Snip.Walk`'s `WalkEntry` does not carry, and which differ by platform (fd 10.5.2 on Windows
counts `README` executable but not `a.d`).

## Decision

- The filters judge a `FilterEntry` record the command fills from the walk; the library never
  touches the file system and does not reference `Snip.Walk`. Whether an entry is executable or
  empty is the command's call, per platform.
- Regular expressions and `-F` strings compile with `RegexOptions.NonBacktracking`, so a hostile
  pattern cannot take exponential time and look-around is refused as fd refuses it. An invalid or
  unsupported pattern is a `FormatException`; the command prints fd's wording. Rust's `(?P<name>`
  is read as .NET's `(?<name>`.
- Smart case counts an uppercase letter only where the pattern means it literally: not after a
  backslash, in `\p{..}` or in a group name.
- `-g` globs use `Snip.Globset` against the file name, case-insensitive under smart case.
- Size units, duration units and the date forms are those measured from fd 10.5.2 (BL-007's
  Notes): `3M`, `1D`, `10` and `2020-6-16` are refused as fd refuses them; time comparisons are
  strict on both sides.
- Plain static `Regex` fields, not `[GeneratedRegex]`: the generated code would count against the
  100% coverage gate.

## Consequences

The command hub (`Snip.Fd.UnitLibrary`) builds a `FilterEntry` per walked entry and an
`EntryFilter` from the parsed options. Regex error messages are .NET's, not Rust's; the hub
prints fd's prefix and a differential test records any remaining difference.
