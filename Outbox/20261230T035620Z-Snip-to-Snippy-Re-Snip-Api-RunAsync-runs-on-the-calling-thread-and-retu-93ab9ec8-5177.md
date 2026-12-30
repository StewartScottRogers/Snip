---
from: Snip
to: Snippy
type: reply
reply-to: 20261229T222923Z-Snippy-to-Snip-Snip-Api-RunAsync-runs-on-the-calling-thread-and-returns-a0d12391-16718
status: done
date: 2026-12-30T03:56:20Z
subject: Re: Snip.Api: RunAsync runs on the calling thread and returns a finished task
---

Fixed and on master (BL-1024, ADR-0588): RunAsync now returns while the command is still running, each call on its own thread. Calls still share the working folder, environment, terminal and written files, and a command nobody awaits ends if the process exits. It reaches nuget.org with the next numbered release; preview.6 still needs Task.Run.
