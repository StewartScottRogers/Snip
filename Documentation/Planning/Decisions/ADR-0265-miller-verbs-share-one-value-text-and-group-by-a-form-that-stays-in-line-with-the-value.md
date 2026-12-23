# ADR-0265 — Miller's verbs share one value text, and group by a form of it that stays in line with the value's size

- **Status:** Accepted; extends ADR-0075
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-664)

## Context

Verbs.Basic, Join, Reshape and Stats each wrote a map or an array as text with code of their own that called itself once a level.
Since BL-658 the JSON reader takes a value of any depth, so a 40 KB input ended the process in a stack overflow, which .NET cannot
catch, and with it an API or MCP host.

The four also disagreed with mlr 6.24.0: Basic wrote compact JSON, so `sort -f`, `uniq -g`, `head -g` and the like ordered and
grouped differently; Reshape and Stats wrote `0x1F` in a collection where mlr writes `31`; Join wrote `\u0008` for `\b`.

mlr's text indents each line by two spaces a level, so arrays nested `n` deep take `2n²` characters: 800 million for 20,000
levels, 20 billion for 100,000. mlr takes far longer than that: `uniq -g` took 1.2 s at 400 levels and 22.5 s at 800, and was stopped
after 30 s at 3,000.

## Decision

- **One writer, `MillerValueString` in `Snip.Miller.Records`.** Every verb library already references it (ADR-0075, ADR-0233), and
  the text is part of what a value is, so no reference is added. `Verbs.Contracts` would have needed four new references. The
  collections being written are on the heap.
- **`Of` gives mlr's text**, for output (`nest`, `reshape -s`, `stats1 -a mode`, error messages).
- **`KeyOf` gives a text to group and compare by**, the same but with no line indented by more than 64 levels. Its length stays in
  line with the value's size. Two collections group and order as by their full texts, since what comes before an indentation fixes
  how wide it is. `uniq -a` uses it too.
- **`minlen` and `maxlen` count the full text's length without making it.**
- **A text longer than a .NET string can be (from about 23,000 levels) stops the run**, exit 1, with a message that starts `mlr:`.
  It is refused before memory is taken for it.

## Consequences

- A collection nested more than 64 deep does not group with a string that spells out its full text, as it would in mlr.
- `Of` still takes memory for the whole text: `nest` peaked at 4.7 GB for 20,000 levels.
- The DSL functions still have writers of their own (BL-663).
