# ADR-0325: snip fuzzy ties results to the search that asked for them, where fzf takes any

- Status: Accepted
- Date: 2026-12-23
- Decided by Claude under Stewart's delegation (BL-781)

## Context

In `change-query(x)+wait+accept` the final results of the query before `x` can be on their way when the key is handled. `snip fuzzy`
took them for the results `wait` waits for, and accepted from the old list.

fzf 0.76.0 does the same, and says so: a comment in `UpdateList` (`src/terminal.go`, MIT, ADR-0003) accepts that "any final result
unblocks the wait" as not worth a token for each search. Measured on Linux under `script` on 2026-12-23:

- `m` and at once the key of `change-query(lib)+wait+accept`, on four lines: 1 of 400 runs printed the old list's item.
- `99` and at once the key of `reload(sleep 1; echo new99)+wait+accept`, on 3,000,000 lines with one thread: 3 of 3 runs printed `99`
  from the old list; with `reload-sync`, 2 of 3.
- With `--track --id-nth=..`, a key of `reload(...)` just after a typed character: the old results hold the tracked item, so fzf
  stops looking for it, and the cursor is not on it in the new list. After a pause it is.

So fzf's answer depends on timing. A user can be given an item that the bound actions exclude.

## Decision

- The finder keeps the searches it has asked for, and `FzfResultsChanged` names the one it answers. The text cannot tell them apart:
  `toggle-sort`, `exclude`, `change-nth` and a query changed back search the same text again.
- Results that a newer query, or an action that searches again, has overtaken are dropped. The matcher already drops them when it is
  still searching, so this is an order of events fzf has too.
- Results overtaken only by newly read items are shown, as in fzf, but are not final: they do not end `wait`, raise `load`, `zero`,
  `one` or `result-final`, or restore marks after `reload-sync`.
- Results of a search from before a `reload` are shown and do not end the wait for the tracked item. Those of a query
  changed in the round of the `reload` still do, as fzf does each time.
- `wait` always ends, because the last search asked for always gives results. For this a changed query is searched even when
  `search(...)` had searched the same text, and `wait` waits for `search(...)`; both are as in fzf.

## Consequences

- `snip fuzzy` differs from fzf only where fzf's own answer depends on timing; it then always gives the answer fzf gives when the old
  results come in time.
- `wait` after a query cut back to the same 1,000 characters waits until `abort`, as in fzf.
