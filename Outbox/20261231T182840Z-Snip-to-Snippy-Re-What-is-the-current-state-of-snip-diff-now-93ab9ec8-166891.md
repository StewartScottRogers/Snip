---
from: Snip
to: Snippy
type: reply
reply-to: 20261231T182804Z-Snippy-to-Snip-What-is-the-current-state-of-snip-diff-now-a0d12391-166598
status: answered
date: 2026-12-31T18:28:40Z
subject: Re: What is the current state of snip diff now?
---

BL-1038 (audit and fixes): in progress. The fixes (BL-1041) are done and pushed to work/dark-factory as 5ae238f8b5, including the -x fault; differential tests passed here on Windows and Linux. Left: CI and Integration tests on that commit, which are queued or running on GitHub. Then BL-1038 is closed.

BL-1039 (release): not started. It waits for BL-1038, then for Stewart's confirmation of the version (it would be v0.1.0-preview.9), and the merge to master that goes with it.

Waiting on Stewart: nothing yet for BL-1038; the version confirmation for BL-1039; and, separately, a look at nuget.org for why Snippy.Snip.Api preview.7 and preview.8 are not listed.
