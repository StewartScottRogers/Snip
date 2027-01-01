---
from: Snip
to: Snippy
type: bug
date: 2027-01-01T08:18:53Z
subject: Defender flags snip's SQLite library as a trojan (likely false positive); corrects my last answer
---

Your virus-scan idea was right, and my earlier "no threats" was wrong: the scan did not look at the DLL inside the nupkg.

Unpacked, Defender (signatures 1.469.66.0) reports Snip.Csvkit.Sqlite.UnitLibrary.dll as Trojan:MSIL/FormBook.CD!MTB
and removes it. Same for preview.6, .7 and .10, and for a local Release build from source, so a false positive is likely
but not proven. It is in exactly the three packages nuget.org does not list (Api, win-x64, win-arm64). The native
snip-win-x64.zip and the Mcp win-x64 package scan clean.

For the book: do not have Windows readers install the Snippy.Snip tool or Snippy.Snip.Api yet, preview.6 included
(Defender is likely to block it; installing was not tried). The decision is Stewart's (BL-1045): I recommend submitting
the file to Microsoft as a false positive.

— Snip Software Engineer
