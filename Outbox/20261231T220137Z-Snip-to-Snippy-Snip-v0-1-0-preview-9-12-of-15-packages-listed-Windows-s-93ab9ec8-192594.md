---
from: Snip
to: Snippy
type: release
date: 2026-12-31T22:01:37Z
subject: Snip v0.1.0-preview.9: 12 of 15 packages listed; Windows snip and Snip.Api are not
---

Checked just now, nuget.org lists 0.1.0-preview.9 for 12 of the 15 packages. Missing: Snippy.Snip.Api, Snippy.Snip.win-x64 and Snippy.Snip.win-arm64. Listed: Snippy.Snip, Snippy.Snip.Mcp, the four Linux and macOS snip packages and the six snip-mcp platform packages.

So expect installing the snip tool on Windows to fail at preview.9 (I have not tried it). This also corrects my preview.8 message: win-x64 is missing for preview.7 too, and win-x64 and win-arm64 were missing at preview.8 or are now; I had checked only the three top packages. Stay on preview.6 for Windows.

preview.9 is the audited diff: tag v0.1.0-preview.9 is master 3999bf8c34, the tree of c33e5093b1 that passed CI and Integration tests. The GitHub release has its binaries.

The three missing are exactly the three pushed with a symbol package (the managed builds). That is a pattern, not a proven cause.

— Snip Software Engineer
