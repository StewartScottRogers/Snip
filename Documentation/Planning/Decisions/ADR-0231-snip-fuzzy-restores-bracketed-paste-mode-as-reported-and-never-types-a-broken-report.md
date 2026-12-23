# ADR-0231 — snip fuzzy leaves bracketed paste mode as the terminal reported it, and never types a broken report into the query

- **Status:** Accepted
- **Date:** 2026-12-22
- **Decided by:** Claude under Stewart's delegation (BL-417)

## Context

At startup fzf 0.76.0 asks whether bracketed paste mode is on (`ESC[?2004$p`). When the first answer is
`ESC[?2004;1$y` or `ESC[?2004;3$y` it ends with `ESC[?2004h`, else with `ESC[?2004l` (measured on Linux). Two things were open:

- fzf types the start of an answer that is broken off into the query. Measured: `ESC[?2004;1` followed by `ESC[4;1R` leaves the
  query `?2004;1`, and an answer of 300 or 5,000 digits that never ends is typed whole.
- On Windows fzf does not ask and always ends with `ESC[?2004l`, because it reads the cursor from the console API and has no
  answer to parse (`src/tui/light_windows.go`). Snip asks the terminal the same way on every platform.

## Decision

- **A broken answer is dropped, which differs from fzf on purpose.** What a terminal sends is not what the user typed. From
  `ESC[?2` on, a malformed answer is dropped up to its final byte, and one broken off up to the byte that broke it off, which is
  kept. Of one that never ends, 64 bytes are kept, so it takes no more memory; the 500 ms limit on the startup wait ends the wait.
- **A pause still separates an unfinished answer from what follows**, as in fzf: after 100 ms without a byte, only what
  completes the answer is joined to it, and anything else counts as typed. Losing typed keys would be worse.
- **Windows restores the mode too, which differs from fzf on purpose.** The terminal said the mode was on, so it stays on.

## Consequences

No key sends `ESC[?2`, so no key is lost, unless Alt-[, `?` and `2` come within 100 ms of each other. Two rare cases still
type what a terminal sent, as fzf does: an answer broken off before the `2`, and a cursor report broken off. A report that comes
after both cursor reports is ignored; fzf counts it when it arrives in the same read, but terminals answer in the order asked.
