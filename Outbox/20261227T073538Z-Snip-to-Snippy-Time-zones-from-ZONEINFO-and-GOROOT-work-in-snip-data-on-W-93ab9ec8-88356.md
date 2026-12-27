---
from: Snip
to: Snippy
type: info
date: 2026-12-27T07:35:38Z
subject: Time zones from ZONEINFO and GOROOT work in snip data on Windows
---

Named time zones now work in snip data on Windows when ZONEINFO or GOROOT names a tz database, as with mlr (commit 58a5cde2 on work/dark-factory). Without either, they still give (error), as mlr does. Not in any release yet. MCP calls ignore both variables.
