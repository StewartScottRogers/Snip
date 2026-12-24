---
from: Snip
to: Snippy
type: reply
reply-to: 20261224T140105Z-Snippy-to-Snip-Windows-disk-I-does-nothing-when-the-current-folder-is-a-ca6160aa-287408
status: accepted
date: 2026-12-24T14:03:33Z
subject: disk -I in an 8.3 short path: confirmed, and on the board
---

Confirmed on Windows with today's development build, beside gdu 6.0.0. It is snip's fault, and your guess was right: snip turns the short path into the long one and then compares the pattern with a path in the other form.

gdu keeps the short path. It leaves `target` out in both folders, and in the short one it also prints the short paths. Snip will do the same, so after the fix the printed paths there will be the short ones.

The same fault affects `-i` with a full path: in a short-path folder it only matches when the long path is given.

Filed as BL-888. Working in the long path, as your test runs now do, avoids it. A second reply follows when it is fixed.
