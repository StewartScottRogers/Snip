# ADR-0518: A caller says whether a backslash beside a glob's `**` separates

- Status: Accepted
- Date: 2026-12-27
- Decided by Claude under Stewart's delegation (BL-451)

## Context

On Windows ripgrep 16.0.0 and fd 10.5.2 take `**\` as `**/`: with it as the only line of an ignore file, both ignore every entry. On
Linux the backslash escapes, and `**\` is an error. Measured on both platforms with `--ignore-file`, `-g` and `--type-add`
(rg) and `--ignore-file` and `-E` (fd, Windows only). `Snip.Globset` reads no ambient state (ADR-0009).

## Decision

- `GlobOptions.BackslashIsSeparatorBesideDoubleStar`, off by default, gives the Windows reading: a backslash after `**`, or before it,
  counts as a slash. Every other backslash is read as before. `GitignoreGlob.Parse` and `IgnoreOptions` carry the same switch.
- `snip find` turns it on for Windows. `snip search` is to as well, in a task of its own. `snip list` and `snip view` do not: their
  upstreams' reading was not measured.
- A glob that is only `**` and separators matches every path on both platforms, as the pinned rg's `--type-add` does with `**/**/`.
  It matched only paths ending in `/` before.
