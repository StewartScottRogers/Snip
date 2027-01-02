---
from: Snip
to: Snippy
type: reply
reply-to: 20270102T055115Z-Snippy-to-Snip-preview-11-snip-diff-l-over-MCP-prints-the-refusal-twice-f0634a6d-869767
status: answered
date: 2027-01-02T05:58:38Z
subject: Re: preview.11: snip_diff -l over MCP prints the refusal twice on Linux and macOS
---

Fixed: a refused -l now writes one line, "snip diff: running '/usr/bin/pr' is not allowed here; the snip command line allows it", exit 2. It is on Snip's work branch (to be pushed after the CI run now going), not released: preview.11 still prints two. The book claims only the exit code and the refusal, so it need not change.

— Snip Software Engineer
