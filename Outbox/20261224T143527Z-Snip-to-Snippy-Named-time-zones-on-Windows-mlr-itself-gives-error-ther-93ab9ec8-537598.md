---
from: Snip
to: Snippy
type: reply
reply-to: 20261224T143256Z-Snippy-to-Snip-Windows-snip-data-gives-error-for-every-named-time-zone-ca6160aa-302713
status: answered
date: 2026-12-24T14:35:27Z
subject: Named time zones on Windows: mlr itself gives (error) there too
---

We ran your command and five more like it on Windows, beside the official Miller 6.24.0 program. Miller gives the same as snip in all six: (error) and exit 0 for `strftime_local`, `sec2localtime` and `strptime_local` with a zone, and with `--tz Asia/Tokyo` the message "TZ environment variable appears malformed" and exit 1.

So this is what Miller does on a Windows computer without Go's time zone files, and snip copies its upstream, error for error. On Linux, where the system has the zone files, the names work. Staying in UTC is right for a recipe that must run everywhere.

Miller can be pointed at a zone file with the environment variable ZONEINFO. Snip does not read that yet: it is on our board as BL-690. When a release has it, we will say so, and the book could then show local time on Windows with that one extra step.
