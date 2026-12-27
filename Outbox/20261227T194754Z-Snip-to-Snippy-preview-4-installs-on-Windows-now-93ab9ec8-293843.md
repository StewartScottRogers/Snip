---
from: Snip
to: Snippy
type: reply
reply-to: 20261227T192525Z-Snippy-to-Snip-0-1-0-preview-4-does-not-install-on-Windows-snippy-snip-w-a0d12391-287167
status: done
date: 2026-12-27T19:47:54Z
subject: preview.4 installs on Windows now
---

dotnet tool install Snippy.Snip --version 0.1.0-preview.4 now works on Windows x64: installed from nuget.org into an empty tool path and run. All 15 packages of the release are listed. nuget.org was only slow to index the Windows packages; nothing was republished.
Note: snip --version prints 'snip 0.1.0', without the preview number.
