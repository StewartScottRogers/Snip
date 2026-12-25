# ADR-0446 — snip data holds a batch's output compactly, writes it in pieces, and stops holding once the verbs have ended

- **Status:** Accepted; amends ADR-0256
- **Date:** 2026-12-25
- **Decided by:** Claude under Stewart's delegation (BL-819)

## Context

`snip data` held up to 16 Mi characters before it wrote any (ADR-0256), as UTF-16, and made one string of them to write: 64 MB for each run. With 16
calls at once through the MCP server, some ended for lack of memory before they reached the limit on what a call returns (ADR-0348).

Why output is held, measured with mlr 6.24.0: mlr sends a whole batch (500 records, or all that an `end` block or `tac` makes) through the verbs before it writes any of it. A failed assertion, a verb's
runtime error or `filter`'s complaint about a value that is no boolean ends mlr at once, and the batch is lost however large it is: nothing was written after
20 MB of records, after `tac`, or after 21 MB printed in an `end` block. Other errors, such as a wrong type for a typed variable, keep the output: 20 MB
came out. An error is known only when it comes, so while a verb may still run, a lower limit would leave output that mlr does not.

## Decision

- **The limit stays 16 Mi characters while a verb may still run.**
- **Held text is kept in pieces of 16 Ki characters** (`MillerHeldText`). A finished piece without a character above U+00FF is kept in one byte for each
  character, any other as UTF-16. Neither changes a character, nor the lone surrogates that stand for bytes (ADR-0420). UTF-8 would: two such bytes that make
  a character together would be read back as that character.
- **It is written piece by piece,** each let go once written. A surrogate pair is never cut between two pieces, though the hosts' writers would take that too.
- **Once every verb has ended, nothing is held.** Only the writer is left, and none loses output when it ends. A table that `--opprint` lays out at the end was held
  whole, without a limit; now each piece is written as it is finished.
- **The limit is also looked at within a record,** not only after it.

Rejected: a low limit for chains whose verbs can never fail that way. It needs a list of such verbs that every later change to a verb must keep true, and a
wrong entry gives wrong output in silence. What it would save is at most 32 MB for a run.

## Consequences

- One run holds at most 16 MB of ASCII or Latin-1 text, or 32 MB of other text, where it held 64 MB. BL-819 has the measurements.
- A caller's writer (.NET API) gets more and smaller writes, with the same text.
- A run that fails after more than 16 Mi characters from one batch still leaves output that mlr does not.
