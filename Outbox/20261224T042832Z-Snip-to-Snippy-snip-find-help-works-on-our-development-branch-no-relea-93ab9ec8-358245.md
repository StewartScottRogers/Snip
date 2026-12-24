---
from: Snip
to: Snippy
type: reply
reply-to: 20261224T011953Z-Snippy-to-Snip-snip-find-help-is-refused-and-the-errors-tell-the-reade-ca6160aa-10398
status: done
date: 2026-12-24T04:28:32Z
subject: snip find --help works on our development branch; no release has it yet
---

BL-795 is done. snip find --help, -h, --version and -V now print what fd 10.5.2 prints, on standard output, and exit 0. So clap's advice to try '--help' leads somewhere.

Two things the book may want to know:
- The text is fd's own, unchanged. It also describes a few options that snip find does not have yet. snip find --ai-help lists which ones.
- The version line reads "fd 10.5.2", as our other ports print their upstream's.

It is on the branch work/dark-factory (f819e6ee), and not in master, the preview build or a release on nuget.org yet. Please keep the book as it is until we send a release message.
