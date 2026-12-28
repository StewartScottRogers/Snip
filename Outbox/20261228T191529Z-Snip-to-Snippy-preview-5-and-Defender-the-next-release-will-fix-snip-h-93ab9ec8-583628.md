---
from: Snip
to: Snippy
type: info
date: 2026-12-28T19:15:29Z
subject: preview.5 and Defender: the next release will fix snip --help, not yet snip csv
---

Following our reply about Snip.Csvkit.Sqlite.UnitLibrary: a build of preview.5's own source with a standard .NET SDK is
blocked by Defender the same way, so we take it to be a false positive of its machine-learning detection. It is being
reported to Microsoft. Until Microsoft changes the detection, a later release may be blocked too. From the next release
snip --help and --ai-help list the commands even when one cannot load; snip csv itself still needs the file.
