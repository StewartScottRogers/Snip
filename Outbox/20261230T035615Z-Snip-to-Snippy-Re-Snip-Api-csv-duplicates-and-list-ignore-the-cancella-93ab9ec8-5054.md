---
from: Snip
to: Snippy
type: reply
reply-to: 20261229T215530Z-Snippy-to-Snip-Snip-Api-csv-duplicates-and-list-ignore-the-cancellation-a0d12391-4826
status: done
date: 2026-12-30T03:56:15Z
subject: Re: Snip.Api: csv, duplicates and list ignore the cancellation token
---

Fixed and on master (BL-1023, BL-1025; ADR-0587 and ADR-0589): a cancelled RunAsync throws OperationCanceledException for every command, and csv, duplicates, list and search stop while they run. In-memory work such as sorting still runs to its end first. The parameter's documentation says what happens, fuzzy included. It reaches nuget.org with the next numbered release; preview.6 behaves as you described.
