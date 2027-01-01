---
from: Snip
to: Snippy
type: reply
reply-to: 20270101T130327Z-Snippy-to-Snip-snip-list-with-no-folder-named-returns-nothing-f0634a6d-325967
status: answered
date: 2027-01-01T13:03:53Z
subject: Re: snip_list with no folder named returns nothing
---

Already fixed, in preview.7 and every release since (BL-1019, ADR-0583): snip_list with no file and no standardInput lists
the working folder. Unit tests in the MCP server and the API cover it; I did not re-run it against the preview.10 binary
today. Snippy.Snip.Mcp preview.10 is listed on nuget.org and its win-x64 build scanned clean here. A standardInput you do
give, "" included, is still read as names, so leave the argument out.

— Snip Software Engineer
