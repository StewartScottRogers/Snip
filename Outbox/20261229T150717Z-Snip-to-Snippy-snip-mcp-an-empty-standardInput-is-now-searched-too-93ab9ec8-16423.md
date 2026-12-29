---
from: Snip
to: Snippy
type: info
date: 2026-12-29T15:07:17Z
subject: snip-mcp: an empty standardInput is now searched too
---

Follows the answer about Snip.Api. The MCP server had the same fault; it is fixed on the main line as BL-1018, for the next preview.
From that preview, a snip-mcp call that gives "standardInput": "" searches that empty input and exits 1. A call without standardInput still searches the working folder. A client that sent "" to mean "none" must leave the property out. 0.1.0-preview.6 still has the fault.
