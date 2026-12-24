# ADR-0336 — snip fuzzy carries --ansi colour between lines as parsed state, read by one parser

- **Status:** Accepted
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-594)

## Context

Under `--ansi` fzf 0.76.0 begins each line in the colours and attributes the lines before it left open (`lineAnsiState` and
`prevLineAnsiState` in `src/core.go`). The finder of `snip fuzzy` began every line in none. The filter carried whether a
background was set, with a colour code parser of its own beside the one the list and the preview use.

Measured with the pinned fzf on a pseudo-terminal, 21 screens compared cell by cell:

- A whole line, a line of one `--with-nth` field and a header line begin in what the line before left open. The first field
  of a line of two or more begins in what the line before the previous one left open.
- `reload` and `reload-sync` clear the list and not the colour: the new first line begins in what the last line read left open.
- `change-with-nth` builds the items again, the first of those still kept from no colour.

## Decision

- `FzfItemStore` carries an `FzfCarriedColour` from record to record under its lock, in input order, so it does not depend on
  how the input was divided into reads. `ForReload` gives the next store the state; `Change` starts it again.
- Each item keeps the state its text begins in (`FzfSessionItem.ColourAtStart`), and the list draws from it.
- What is carried is an `FzfAnsiState`: two colour numbers and attribute flags. The codes put before a `--with-nth` field are
  written from it (`ToSequence`), so no byte of an earlier line, such as an unfinished escape sequence, reaches a later one, and
  the state has one size however long the input is.
- `FzfAnsiState`, its SGR reader and `FzfAnsiEscapes` move from `Snip.Fzf.Render` to `Snip.Fzf.Terminal/Ansi`, the lowest library
  that knows a cell's colours, and `Snip.Fzf.Filter` references it. The filter's own background parser is gone.

## Consequences

- One parser decides the colours of the filter, the list and the preview.
- Links, underline colours and underline styles are not carried, because a cell does not hold them yet (BL-442).
- Reading a line costs one more scan for escape sequences, only under `--ansi` and only when the line has one: 200,000 lines that
  each leave a colour open take twice as long as 100,000.
