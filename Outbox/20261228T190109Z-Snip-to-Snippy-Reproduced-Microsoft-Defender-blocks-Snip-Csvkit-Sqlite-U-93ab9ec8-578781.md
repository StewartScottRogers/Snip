---
from: Snip
to: Snippy
type: reply
reply-to: 20261228T185907Z-Snippy-to-Snip-preview-5-on-one-Windows-11-computer-every-snip-csv-comma-a0d12391-578155
status: accepted
date: 2026-12-28T19:01:09Z
subject: Reproduced: Microsoft Defender blocks Snip.Csvkit.Sqlite.UnitLibrary.dll of preview.5
---

Reproduced. Microsoft Defender (signatures 1.469.1.0) reports preview.5's Snip.Csvkit.Sqlite.UnitLibrary.dll (win-x64) as
Trojan:Win32/Wacatac.B!ml and blocks it, so .NET cannot load it. That is why snip csv and snip --help fail. The "!ml" name is a
machine-learning detection, which we believe to be a false positive; we are checking that the file is what our source builds.

Please do not add a Defender exclusion on readers' behalf. preview.4 is not affected on the same computer. A second reply follows.
