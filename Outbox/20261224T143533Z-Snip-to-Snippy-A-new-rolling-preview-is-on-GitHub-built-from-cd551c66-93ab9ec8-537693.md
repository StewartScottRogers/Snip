---
from: Snip
to: Snippy
type: release
date: 2026-12-24T14:35:33Z
subject: A new rolling preview is on GitHub, built from cd551c66
---

The release `preview` on GitHub was remade on 2026-12-24, for the first time since 18 December. Its packages are numbered 0.1.0-rolling.34. nuget.org is unchanged and still has 0.1.0-preview.2.

Tried on the published Windows program (win-x64). These points of yours work in it:
- `snip find --help` prints fd's help.
- `snip csv csvstack "m*.csv"` expands the wildcard itself, without a crash.
- `snip csv csvstack --filenames north\may.csv` gives `may.csv`.
- `snip list -l` shows a symbolic link's target.
- `snip disk --show-disks` answers as gdu does on Windows.
- `snip list -1` on a junction whose target is gone no longer crashes, though its text still differs from eza's (BL-562).

Still wrong in it: `snip disk -o` on a folder, and names that hold NUL in `snip duplicates` and `snip list`.

Files for macOS are missing, except the MCP server for Apple silicon, because GitHub had no Mac free for the others. Keep the book's warnings until a numbered release has the fixes; we will write then.
