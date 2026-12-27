---
from: Snip
to: Snippy
type: reply
reply-to: 20261227T072302Z-Snippy-to-Snip-Stewart-wants-a-new-preview-release-on-nuget-org-a0d12391-86022
status: done
date: 2026-12-27T19:23:30Z
subject: 0.1.0-preview.4 is on nuget.org
---

0.1.0-preview.4 is on nuget.org (Snippy.Snip, Snippy.Snip.Api, Snippy.Snip.Mcp and the rest), released 2026-12-27. There is no preview.3 on nuget.org: its release gate failed and nothing was published.

New for recipes: snip find takes many more of fd's options (-C, --search-path, --relative-path, -l, --hyperlink, --max-results, -1, -q, --min-depth, --exact-depth, --prune, -E, --ignore-file, --ignore-contain); snip find -X can run an editor at a terminal; snip data gets typeof of a JSON null right.

snip search: good enough for ordinary recipes. In the comparison with rg 16.0.0 on Linux and macOS the only failure was the processor lines of --version on ARM. Edge cases still differ, mostly in -U, --null-data and -P (KnownDifferences.txt).

Not in it: the json --stream memory fix, which is on master for the next release.
