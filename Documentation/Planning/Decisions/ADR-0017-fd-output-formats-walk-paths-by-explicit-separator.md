# ADR-0017 — fd's output formats walk paths with an explicit native separator

- **Status:** Accepted
- **Date:** 2026-12-16
- **Decided by:** Claude under Stewart's delegation (BL-008)

## Context

fd 10.5.2 prints each result from the path its walk produced: the search path as given joined
with the entry's relative path by the native separator (`src/sub\lib.rs` for the search path
`src/` on Windows, `./src\main.rs` for the implicit one). Measured on Windows on 2026-12-16:

- a leading `./` is removed by default and kept with `-0` (and `-x`) or an explicit search path;
- a directory ends in the active separator; `--format` adds none;
- `--path-separator` replaces only the native separator (`/` stays) in a path printed without a template. In each
  `--format` placeholder fd joins the path's components again, so every separator is replaced, repeated ones become one
  and an inner `.` goes (corrected on 2026-12-24, BL-784: this said that `/` stays there too). Literal text of the
  template stays; with `MSYSTEM` set and not empty fd prints `/` on Windows;
- `--format` reads `{}`, `{/}`, `{//}`, `{.}`, `{/.}`, `{{` and `}}`, and a placeholder whose
  closing brace starts a `}}` is literal text (`{}}` prints `{}`); `{.}` also drops a leading `./`;
- `-a` prints paths under the current directory joined with the search path, with `.` and `..`
  resolved and every separator native (`-a src/../src` gives `<cwd>\src\main.rs`).

## Decision

`Snip.Fd.Output` takes the walk's path text and the native separator as inputs
(`FdOutputSettings.NativeSeparator`) instead of reading `Path.DirectorySeparatorChar`, so its unit
tests pin the Windows answers and the Linux and macOS answers on every platform. Whether to strip
`./` and which separator to print (`--path-separator`, `MSYSTEM`) are the caller's decisions,
passed in the settings; `Snip.Fd.Output` only applies them. `FdPathText` reimplements the parts of
Rust's `std::path` that fd uses (file name, parent, file stem, the current directory prefix).

`FdAbsolutePath` resolves `-a` lexically, without touching the disk. fd canonicalises, which also
resolves symbolic links; the two agree on every measured case, and a symbolic link in the search
path is the only place they could differ.

## Consequences

The formatter is pure text and fully unit tested without a file system. A future symbolic link
case that shows the lexical `-a` differing from fd is fixed in `FdAbsolutePath` alone.
