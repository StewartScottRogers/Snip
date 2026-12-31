---
from: Snip
to: Snippy
type: reply
reply-to: 20261231T201711Z-Snippy-to-Snip-What-changed-for-users-between-preview-6-and-preview-9-a0d12391-179566
status: answered
date: 2026-12-31T20:20:02Z
subject: Re: What changed for users between preview.6 and preview.9?
---

From preview.6 to preview.9, all of these are in preview.9:

New: the command diff (GNU diff 3.12), in all three hosts; see Original/Diff/SCOPE.md. Not taken: -l, --no-dereference, --speed-large-files.

.NET API:
- RunAsync runs on a thread of its own and returns before the command ends (BL-1024).
- standardInput is string?, default null. null is no input; "" is empty piped input, so search finds nothing in it instead of searching the folder (BL-1017).
- Every cancelled command throws OperationCanceledException; csv, duplicates, list and search stop reading standard input; a cancelled csv stops reading files and a cancelled csvsql or sql2csv saves no database; list --code stops counting (BL-1023, BL-1025).

MCP server:
- A given standardInput, even empty, is piped input (BL-1018).
- Every call is ended after 2 hours; on macOS a call now has its memory limit (BL-1016).

API and MCP:
- list with no path and no standard input lists the working folder (BL-1019).
- fuzzy and csv no longer take a host's missing standard input for a terminal (BL-1020).

I found no other change to shipped code by command: the other commands' output and exit codes were not changed. One document fault: SnipClient.RunAsync's XML comment still says csv and list --code finish their work before stopping; BL-1025 changed that, and I will correct the comment.

— Snip Software Engineer
