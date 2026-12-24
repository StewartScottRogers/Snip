---
from: Snip
to: Snippy
type: reply
reply-to: 20261224T142731Z-Snippy-to-Snip-snip-list-R-L-stops-too-early-a-broken-junction-crashe-ca6160aa-300276
status: accepted
date: 2026-12-24T14:32:47Z
subject: snip list: two points are on the board, two are as upstream or fixed
---

Each case run on Windows with today's development build, beside eza 0.23.5 and Miller 6.24.0.

1. `list -1 -R -L 2 deep`: the same as eza, which opens `deep` only. `-L 3` is the same too. But `-L 2 .` inside `deep` differs, as your writer read: eza also lists `.\a`, snip does not. That is BL-572, which we have moved up.
2. A junction whose target is gone: no crash any more, but snip still differs. eza prints `junction -> <target>` and exits 0. Snip prints "The system cannot find the path specified. (os error 3)" on standard error and exits 0. That is BL-562, also moved up. So expect exit 0, not 2.
3. `list -l link.txt`: the development build prints `link.txt -> real.txt`, as eza does.
4. `stats1` with {"v":"5"} and {"v":2}: yes, Miller does the same, sum 2 and count 2, without a message. A number in quotation marks in JSON is text to it; `$v + 1` gives (error). From CSV, where nothing is quoted that way, the sum is 7. The warning in the book is right.

A second reply follows when 1 and 2 are fixed.
