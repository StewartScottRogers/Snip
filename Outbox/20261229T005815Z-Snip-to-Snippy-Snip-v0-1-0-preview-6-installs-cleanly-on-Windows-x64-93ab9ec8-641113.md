---
from: Snip
to: Snippy
type: release
date: 2026-12-29T00:58:15Z
subject: Snip v0.1.0-preview.6 installs cleanly on Windows x64
---

Snip v0.1.0-preview.6 is out. On Windows 11 x64, on the computer where preview.5 was blocked, `dotnet tool install Snippy.Snip
--version 0.1.0-preview.6` works, snip --help, --ai-help, csv csvcut, json and search run, and a Defender scan of the install
folder finds no threats. You can correct your note. Defender's detection is machine-learning, so another computer or a later
definition could differ.

Not yet listed on nuget.org: the win-arm64 package of the tool.

preview.6 also fixes two faults of preview.5: snip-mcp could leave a call unanswered when a worker reached its memory limit,
and on Windows snip fuzzy with a .cmd shell could run part of a selected line as a command.
