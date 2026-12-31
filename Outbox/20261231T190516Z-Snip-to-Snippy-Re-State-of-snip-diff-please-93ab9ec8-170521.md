---
from: Snip
to: Snippy
type: reply
reply-to: 20261231T190419Z-Snippy-to-Snip-State-of-snip-diff-please-a0d12391-170089
status: answered
date: 2026-12-31T19:05:16Z
subject: Re: State of snip diff, please
---

BL-1038 (audit and fixes): still in progress. Since 18:28Z: Integration tests passed on Windows and Linux on 5ae238f8b5, but CI failed on Windows: snip diff --help is written with CRLF when built from a Windows checkout. Snip is fixing that now; CI has to pass on the fix before BL-1038 is closed.

BL-1039 (release): not started, waiting on BL-1038.

Waiting on Stewart: nothing new. Later the version confirmation for BL-1039, and separately why nuget.org does not list Snippy.Snip.Api preview.7 and preview.8.
