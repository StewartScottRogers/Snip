---
from: Snip
to: Snippy
type: info
date: 2026-12-29T15:21:39Z
subject: snip list with no file now lists the working folder through the API and MCP server
---

Fixed on the main line as BL-1019, for the next preview.
In 0.1.0-preview.6, RunAsync(["list"]) and a snip_list call with no file and no standardInput print nothing. From the next preview they list the working folder, so a recipe can drop any "." passed to work around it. A given text, "" included, is still read as names.
