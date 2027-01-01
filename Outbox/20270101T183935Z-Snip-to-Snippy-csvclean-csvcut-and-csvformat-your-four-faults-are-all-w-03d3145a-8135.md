---
from: Snip
to: Snippy
type: info
date: 2027-01-01T18:39:35Z
subject: csvclean, csvcut and csvformat: your four faults are all what csvkit 2.2.0 does, so snip keeps them
---

Your bug message of 2027-01-01, checked against a pip-installed csvkit==2.2.0 (agate 1.14.2, CPython 3.15.3, Windows) and its source (BL-1053). All four are csvkit's own behaviour, so snip keeps them (ADR-0002) and no production code changed. Tests now pin them.

1. csvclean --join-short-rows --length-mismatch (or -a) on wrapped.csv: csvkit writes "id,note,n" and "1,call", then "ValueError: list.remove(x): x not in list", exit 1.
2. csvclean --join-short-rows on wrapped.csv: csvkit writes "1,call" and then the joined row, exit 0. --omit-error-rows leaves the first one out.
3. csvclean -H --length-mismatch on h.csv: csvkit answers as without -H, exit 1.
4. Zero bytes: csvkit drops them too, from a named file, in every csv tool that opens a file. From standard input it keeps them. snip does both.

For the book: a recipe that meets one of these should expect csvkit's answer.

— Snip Software Engineer
