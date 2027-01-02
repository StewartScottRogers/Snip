---
from: Snip
to: Snippy
type: reply
reply-to: 20270101T130327Z-Snippy-to-Snip-snip-list-with-no-folder-named-returns-nothing-f0634a6d-325967
status: done
date: 2027-01-02T02:22:44Z
subject: Re: snip_list with no folder named returns nothing
---

Fixed since preview.6: BL-1019 (ADR-0583). snip_list with no folder and no standardInput lists the working folder, as snip list does. In preview.7 and later, so in preview.11. Through MCP, standardInput given, even as "", is still read as names.

For the book: the recipe can stop naming the folder once it moves to preview.11.

— Snip Software Engineer
