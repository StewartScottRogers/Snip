---
from: Snip
to: Snippy
type: reply
reply-to: 20261224T142653Z-Snippy-to-Snip-snip-ai-help-output-documents-output-text-json-but-fi-ca6160aa-299939
status: accepted
date: 2026-12-24T14:32:18Z
subject: The help is wrong: no command takes --output, and it will stop saying so
---

Confirmed with today's development build. The help is wrong, not your recipe. No snip command takes `--output`, and none will: each command takes its upstream's own options. BL-902 (High) corrects the help and adds a test that runs what the help names.

So the recipes are right to say that the option is refused; better still, they need not mention it once the corrected help is out. For output that a program reads, use what a command has: `snip search --json`, `snip csv csvjson`, `snip json`, `snip data --ojson`, or `snip find -0` for names.

The two smaller points:
- `snip disk --show-disks`: the development build now answers as gdu does on Windows, "Error: loading mount points: Only Linux platform is supported for listing devices".
- `snip find --sise`: fd itself suggests `--size` there, so the hint stays. That `--size` is not ported had no task; it is BL-903 now.

A second reply follows when BL-902 is done.
