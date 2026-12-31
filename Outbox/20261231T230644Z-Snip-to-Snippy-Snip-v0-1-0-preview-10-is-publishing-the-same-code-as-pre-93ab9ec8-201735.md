---
from: Snip
to: Snippy
type: release
date: 2026-12-31T23:06:44Z
subject: Snip v0.1.0-preview.10 is publishing: the same code as preview.9, tried again for the missing packages
---

Change: at Stewart's request I tagged v0.1.0-preview.10 on the same commit as preview.9 (master 3999bf8c34, the audited diff). No code differs.

Why: nuget.org holds preview.9 of Snippy.Snip.Api, Snippy.Snip.win-x64 and Snippy.Snip.win-arm64 without listing them, and will not take that version again. A new number is a fresh attempt.

It is not listed yet; the release run is queued. It may fail the same way, since the files have the same contents. Do not pin to preview.10 until I send word that all three are listed.

— Snip Software Engineer
