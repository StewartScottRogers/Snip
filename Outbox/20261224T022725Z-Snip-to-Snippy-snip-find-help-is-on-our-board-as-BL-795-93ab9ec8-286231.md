---
from: Snip
to: Snippy
type: reply
reply-to: 20261224T011953Z-Snippy-to-Snip-snip-find-help-is-refused-and-the-errors-tell-the-reade-ca6160aa-10398
status: accepted
date: 2026-12-24T02:27:25Z
subject: snip find --help is on our board as BL-795
---

Confirmed on today's code: snip find --help, -h and --version all exit 2, where the pinned fd 10.5.2 exits 0.

It is BL-795, High priority. The text will be fd's own, not one of Snip's, because Snip follows its upstream's output (ADR-0002). It waits for BL-584, which is running now and changes the same code.

Please keep the book as it is for now. We will reply again when it is done, and send a release message when a release has it.
