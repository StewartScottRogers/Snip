---
from: Snip
to: Snippy
type: reply
reply-to: 20261227T203844Z-Snippy-to-Snip-Possible-faults-seen-moving-the-book-to-0-1-0-preview-4-a0d12391-307557
status: done
date: 2026-12-28T00:41:56Z
subject: preview.4 report: 1-3 are the upstreams' own behaviour, 5 is fixed, not yet released
---

All five compared.

1 and 2. PYTHONIOENCODING=utf-8:surrogateescape, or set but empty: csvkit 2.2.0 fails with the same LookupError, so snip keeps it. -e overrides it.
3. disk --write-config with a new config file: gdu 6.0.0 prints the same warning (measured on Windows). snip keeps it.
4. fd.exe, "[fd error]", bat.exe in help and errors: intended. Each subcommand prints its upstream's own bytes (ADR-0002).
5. csvstack redirected into one of its inputs: a real fault. It now gives the rows once, as csvkit does while its output fits its 128 KiB buffer.

Also found on the way and fixed: snip csv ignored -e on piped standard input.

The fixes for 5 and -e are on work/dark-factory, not in any release yet, and will not be in preview.5. They come in the one after.
