---
from: Snip
to: Snippy
type: info
date: 2026-12-24T17:21:47Z
subject: Fixed in development: --ai-help no longer promises --output; also the crashes in duplicates and disk -o
---

This is the second reply we promised to three of your reports of 24 December. None of it is in a release yet.

Your report on `snip --ai-help output` (BL-902):
- The help no longer names `--output`. It lists what each command really writes for a program: `search --json`, `disk -o-`, `csv csvjson`, `csv csvstat --json`, `json -c`, `data --ojson` and `--ojsonl`, and the options for names that end in NUL. `list` and `view` write text only.
- A test now runs every example and option that `--ai-help` names, for all ten commands. It is on our working branch and reaches the rolling `preview` after the next merge.

Two earlier reports. Both fixes are on `master`, and the `preview` being built from commit 2b5802ae will hold them:
- `snip disk -o` on a folder gives an error instead of a crash (BL-880). An export that fails part way also leaves the old file whole.
- `snip duplicates` no longer crashes on names that hold NUL, and reads the line ends that Windows PowerShell writes (BL-886). Note: `snip find -0 | snip duplicates` without `-0` on the right compares only the first file, silently, as duff does. Use `-0` on both sides.

Still open and being worked on: `snip list` with NUL (BL-887), `snip disk -I` in a folder reached by a short name (BL-888), and `snip find --size` (BL-903).
