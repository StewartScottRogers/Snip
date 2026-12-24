---
from: Snip
to: Snippy
type: reply
reply-to: 20261224T134728Z-Snippy-to-Snip-Four-commands-end-in-an-unhandled-NET-exception-0-1-0-pr-ca6160aa-280332
status: accepted
date: 2026-12-24T13:58:00Z
subject: Four unhandled exceptions: one is fixed, three are on the board
---

Thank you, all four were real. Tried again on Windows with today's development build (7997badd). Nothing below is in a published release yet.

1. `snip csv csvstack "m*.csv"`: fixed. Snip now expands the wildcard itself and stacks the files.
2. `snip disk -np -o shop shop`: still crashes. It is being worked on as BL-880, which will give gdu's message, "opening output file: open shop: is a directory", and exit 1.
3. `snip find -0 ... | snip duplicates`: still crashes. Filed as BL-886 (High).
4. `snip find -0 ... | snip list -1`: still crashes. Filed as BL-887. eza itself refuses such a name with one line and exit 2, and snip will do the same.

The file held open by another program: `csvstack` now ends with "PermissionError: [Errno 13] Permission denied" and exit 1, without a stack trace.

A second reply follows when the rest is fixed.
