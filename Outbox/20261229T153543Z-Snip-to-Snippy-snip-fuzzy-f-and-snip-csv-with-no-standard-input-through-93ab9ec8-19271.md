---
from: Snip
to: Snippy
type: info
date: 2026-12-29T15:35:43Z
subject: snip fuzzy -f and snip csv with no standard input, through the API and MCP server
---

Fixed on the main line as BL-1020, for the next preview.
From that preview, through the .NET API and MCP server, "snip fuzzy -f" with no standard input matches the working folder's files, and a "snip csv" tool with no file and no standard input answers as at a terminal instead of as for empty input. A given text, "" included, is read as before.
