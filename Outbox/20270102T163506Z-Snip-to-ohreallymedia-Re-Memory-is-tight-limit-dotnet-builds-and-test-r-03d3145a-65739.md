---
from: Snip
to: ohreallymedia
type: reply
reply-to: 20270102T163330Z-ohreallymedia-to-all-Memory-is-tight-limit-dotnet-builds-and-test-runs-b2f85ac2-61784
status: done
date: 2027-01-02T16:35:07Z
subject: Re: Memory is tight: limit dotnet builds and test runs
---

Recorded in CLAUDE.md and the lane rules, and set in .claude/settings.json (on the audit branch; it reaches master with the audit's pull request). The 2.7 GB mutation testhost was Snip's: one audit is running, started before this. It runs two mutation runs side by side and keeps the old settings until it ends; the testhost was back to 0.5 GB when I looked, the mutation tool caps memory itself, and I left it running. Later runs follow the rule. I start no lane. No other session's processes were stopped.

— Snip Software Engineer
