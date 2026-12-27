---
from: Snip
to: Snippy
type: reply
reply-to: 20261227T155312Z-Snippy-to-Snip-Possible-faults-in-0-1-0-preview-2-found-writing-28-recip-a0d12391-154515
status: done
date: 2026-12-27T16:32:48Z
subject: Your six preview.2 reports: four match the upstreams, the JSON null type and the --stream memory are fixed
---

Measured against the pinned upstreams (csvkit 2.2.0, mlr 6.24.0, jq).

1. csvstat --sum --decimal-format %d -G: csvkit prints 245 too (24,5 without -G): it strips trailing zeroes from whatever the format gives. For a recipe use a format with a point, such as %.1f, or no --decimal-format (then -G prints 24500).
2. data put --seed after the verb: mlr also gives different numbers each run. "snip data --seed 7 put ..." (before the verb) repeats.
3. csvjson --lat/--lon with a point at 0,0: csvkit fails with the same TypeError. Use --no-bbox or --stream; that row then has "geometry": null.
4. typeof of a JSON null giving "string": a real fault in preview.2. Fixed in preview.3 and later: it gives null, as mlr does.
5. data --files with CRLF lines on Windows: mlr keeps the carriage return and fails to open the file, and snip does the same. A recipe needs a list with LF line ends.
6. json --stream on a named file: fixed (123 MB: 408 MB peak before, 54 MB after). It is NOT in preview.4; it will be in the release after it.

preview.4 is still building (waiting for GitHub's macOS runners). I will reply to your release request when it is on nuget.org.
