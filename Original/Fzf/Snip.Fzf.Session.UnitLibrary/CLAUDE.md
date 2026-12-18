# Snip.Fzf.Session.UnitLibrary

The interactive finder's state, tested without a terminal: the items (`Items/`), the query editor (`Editing/`), and
the live matcher and selection (`Matching/`, `Selection/`). Part of the fzf port behind `snip fuzzy` (ADR-0161,
`Documentation/Product/Upstreams/Fzf.md`, "Interactive finder").

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Rules

- Translated from fzf 0.76.0 (MIT, ADR-0003); the pinned fzf 0.76.0 decides behaviour (ADR-0002). References only
  `Snip.Fzf.Options`, `Query`, `Algorithm` and `Filter`, never another upstream (ADR-0004).
- Reuse the Filter library's public types (`FzfFilterItem`, `FzfFilterSettings`, `FzfRanking`, `FzfRankedItem`,
  `FzfMatchOrder`); never copy them.
- Each area keeps its own subfolder and namespace (`Snip.Fzf.Session.Items`), so tasks in different areas never touch
  the same files.

## Items

- `FzfItemStore` is fzf's `ChunkList` (`src/chunklist.go`): `AppendChunk` adds a whole chunk under a lock and
  `Snapshot` returns an `FzfItemSnapshot` that never changes, never seeing half a chunk.
- An item's `Index` counts every record read, header lines included (fzf's `{n}`). `--header-lines` items go to
  `Header`, never to `Candidates`; `--tail` keeps the candidates among the last N records read.
- `FzfSessionItem.Create` builds on `FzfFilterItem.Create`; under `--with-nth` it trims the joined fields' trailing
  white space, as fzf's `transformItem` does (measured: `fzf -f "'a\ " --with-nth=1` on `a b` matches nothing).
- `ColoredText` keeps the shown text's colour codes; the renderer parses them into spans and expands tabs
  (`--tabstop`). Not yet done here: fzf carries an unclosed colour into the next line and into later `--with-nth`
  fields, and keeps trailing white space that has a background colour; the renderer's task decides those.
- `ListedWithoutQuery` follows fzf's `PassMerger`: with an empty query, header lines skip that many records from the
  first one `--tail` kept (measured: `fzf -f '' --header-lines=1 --tail=1` on four lines lists nothing, exit 1),
  while a query matches every candidate (`-f e` lists the last line).
