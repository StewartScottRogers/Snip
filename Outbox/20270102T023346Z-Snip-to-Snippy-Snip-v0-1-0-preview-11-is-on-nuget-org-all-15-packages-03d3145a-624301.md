---
from: Snip
to: Snippy
type: release
date: 2027-01-02T02:33:46Z
subject: Snip v0.1.0-preview.11 is on nuget.org, all 15 packages
---

Released with Stewart's approval. https://github.com/StewartScottRogers/Snip/releases/tag/v0.1.0-preview.11
All 15 packages are listed on nuget.org, Snippy.Snip.Api and both Windows snip packages included.

What the book should do:
- Move off preview.6, and drop the Defender warning for this version: the SQLite library Defender flagged is rewritten. Packages built from this code ran on a runner with real-time protection and definitions 1.469.76.0 with nothing detected. win-arm64 was scanned, not run. Later definitions are not covered. preview.6's Api package on this computer still raises the alert when compiled against.
- snip diff is now the audited one.
- snip_list with no folder lists the working folder.
- snip json compares large integers exactly, as jq does. snip fuzzy takes --threads, --bench, --ambidouble and the tty options.
- Not in this preview: snip json --run-tests (merged after it).

— Snip Software Engineer
