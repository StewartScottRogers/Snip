# Snip.Fzf.Session.UnitLibrary

The interactive finder's state, tested without a terminal: the items (`Items/`), the query editor (`Editing/`), and
the live matcher and selection (`Matching/`, `Selection/`). Part of the fzf port behind `snip fuzzy` (ADR-0161,
`Documentation/Product/Upstreams/Fzf.md`, "Interactive finder").

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Rules

- Translated from fzf 0.76.0 (MIT, ADR-0003); the pinned fzf 0.76.0 decides behaviour (ADR-0002). References only
  `Snip.Fzf.Options`, `Query`, `Algorithm`, `Filter` and, for its `Ansi/` alone, `Terminal`, never another upstream (ADR-0004).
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
  (`--tabstop`). Under `--ansi` the store carries the colours a line leaves open into the next (`ColourAtStart`, ADR-0336);
  `ForReload` carries them on into a reload's first record, and a changed `--with-nth` starts again from none.
- `ListedWithoutQuery` follows fzf's `PassMerger`: with an empty query, header lines skip that many records from the
  first one `--tail` kept (measured: `fzf -f '' --header-lines=1 --tail=1` on four lines lists nothing, exit 1),
  while a query matches every candidate (`-f e` lists the last line).

## Matching

- `FzfMatcher` is fzf's `Matcher` (`src/matcher.go`): `Reset(request, cancelRunning)` keeps only the latest waiting
  request; a query change cancels the running search (never published), new items let it finish first. `FzfResultsChanged.Request` is the request answered. Searches run on
  an injected `TaskScheduler` and `await Task.Yield()` after every 1,000 items (`FzfMatchScan.ChunkSize`), so tests step
  them with a manual scheduler and never sleep. The finder's loop awaits `Events`: `FzfResultsChanged`, then
  `FzfMatcherIdle` when nothing waits.
- Ranking is the headless filter's (`FzfRanking.Points`/`Compare`, fzf's `sortable`), and a test checks every query of
  Fzf.md's Filter mode table lists what `FzfMatchOrder.Select` prints. Positions are always on: the ranking needs them.
- `FzfMatchResult` never changes after it is made; the empty query lists `ListedWithoutQuery()` unranked.
  `SearchPaused` (`--disabled`) searches the last query searched while searching was on, as fzf's `input()` does.
- `FzfResultCache` is fzf's `mergerCache` (whole result per query while `ReadCount`, revision and sort are unchanged)
  and `ChunkCache` (a cacheable query's matches, kept when at most a fifth of the candidates, narrow a later query whose
  key has it as prefix or suffix; items read after it are scanned too). `FzfQueryCacheKey` is `buildCacheKey`.
- Measured: 100,000 generated items and a changed query take about 0.6 s on the lane machine.

## Selection

- `FzfSelection` is the cursor, marks and tracking of fzf's `Terminal` (`UpdateList`, `vmove`, `vset`, `selectItem`).
  Measured with fzf 0.76.0 under `script` in WSL (2026-12-18, input `xa ya za a`, Enter's output read): the cursor keeps
  its position when the results change (Up Up, `a` accepts `ya`); `--track` follows the item (`za`); a list that
  shrinks clamps the cursor for good; marks survive a query that hides them; `select-all` and `deselect-all` touch only
  the matches; `-m2` stops at two. The scroll offset is the renderer's, so fzf's offset-keeping branch is not here.
- Marks keep their marking order (fzf prints selections by time). `--tail` drops marks before `FirstKeptIndex`; a
  reload (new major `FzfRevision`) clears them, restoring by `--id-nth` key after `reload-sync`.
- An `--id-nth` key is what `--accept-nth` prints, so `FzfFilterItem.Create` builds it.

## Editing

- `FzfQueryEditor` is the finder's query: text, cursor and one-slot kill buffer, with every edit of fzf's query
  actions (`src/terminal.go`, 0.76.0). It only edits: the actions that call it, and what fzf does when an edit
  returns true because the query was empty (quit, or the `backward-eof` event), belong to the keymap.
- Text is a list of runes: the cursor counts runes, so `backward-char` steps between a letter and its combining mark.
  `CursorColumn(columnsOf)` is the display width of the text before the cursor, measured with the caller's width function (`日本語`, Left: four cells in).
- `FzfWordBoundary` holds fzf's word patterns and `findLastMatch`, which takes non-overlapping left-to-right matches
  (` aB` with `backward-kill-subword` leaves ` `). Words are runs of `\pL\pN`; a combining mark ends one.
  `unix-word-rubout` splits on ASCII white space only (U+3000 does not). `--filepath-word` splits at
  `os.PathSeparator`: `/` on Unix, `\` on Windows, pinned per OS.
- The kill buffer keeps one kill: `abc def`, ctrl-w ctrl-w ctrl-y yields `abc `.
- `transpose-chars` is not an fzf 0.76.0 action (measured: `unknown action: transpose-chars`, exit 2), so the editor
  has none and a test pins its absence.
- Sub-word edits, `put`, `change-query`, `cancel` and `backward-delete-char/eof` exist for the keymap (BL-369).
