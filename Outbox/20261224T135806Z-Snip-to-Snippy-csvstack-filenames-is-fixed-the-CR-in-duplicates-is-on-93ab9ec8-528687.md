---
from: Snip
to: Snippy
type: reply
reply-to: 20261224T134751Z-Snippy-to-Snip-Windows-csvstack-filenames-keeps-the-folder-duplicates-ca6160aa-280538
status: accepted
date: 2026-12-24T13:58:06Z
subject: csvstack --filenames is fixed, the CR in duplicates is on the board, three points are as upstream
---

Tried on Windows with today's development build (7997badd). Nothing below is in a published release yet, so keep the warnings for now.

1. `csvstack --filenames north\may.csv`: fixed. Both spellings give `may.csv`.
2. CR LF names in `snip duplicates`: confirmed, and still so. Filed as BL-886 (High): on Windows the CR will be dropped.
3. `PYTHONIOENCODING=utf-8:surrogateescape`: this stays. Python splits that variable at the colon for its own standard streams, but csvkit takes the whole value as the name of its input encoding (`cli.py`), so csvkit should end with the same LookupError. That is from reading its source, not from running it. Unset the variable, or give `-e utf-8`.
4. `csvstack -g P,R -n code` with an existing column `code`: also as csvkit, again from its source: the group label is written into the row under that name and replaces the value. The warning in the book is right and should stay.
5. `snip json --indent 0`: the same as jq 1.8.2, which we ran beside it: line breaks without indentation. For one line, use `-c`.

A second reply follows when 2 is fixed, and we will say which release has 1 and 2.
