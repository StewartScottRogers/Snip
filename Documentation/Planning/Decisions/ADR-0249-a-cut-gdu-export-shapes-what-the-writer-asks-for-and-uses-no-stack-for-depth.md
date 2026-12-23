# ADR-0249 — A cut gdu export shapes what the writer asks for, and uses no stack for depth

- **Status:** Accepted; replaces ADR-0132's answer for an export with `--summarize`, `--top` or `--depth`
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-281)

## Context

`gdu -o` with `-s`, `-t N` or `--depth N` exports part of the tree (MIT, tag v6.0.0: `internal/report/export.go`). gdu copies
that part into a new tree and encodes the copy, both by recursion. Go grows its stack as needed; .NET ends the process when a
thread's stack is full, and the export of the whole tree recursed once a level too.

## Decision

- `JsonExportShape` answers, for one directory at a time, which children and totals the export writes. `JsonAnalysisWriter`
  asks it as it goes, so `-s` and `--depth` copy nothing. `-t` keeps only the directories that lead to its files.
- The choice of the top files is `DiskListingSelector`'s, ranked by apparent size whatever `-a` says, as gdu does.
- The writer, the walk for the top files and their totals keep the directories they are in on the heap, not the stack.
- As in gdu, `-s` wins over `-t`, which wins over `--depth`; this is not a listing's order. A cut export leaves out a
  directory's own `dsize`, because gdu's copy does not carry it.

## Consequences

- `snip disk -o` costs no stack for depth: `DiskUsageTotals`, which totals the scan before it, now keeps its directories on the
  heap too (snip ended with a stack overflow at 5,000 levels, where gdu wrote the export). Storing a scan with `--db`, a listing
  with `--depth` and reading an export with `-f` still recurse.
- The export is still built whole in memory before it is written, as before.
