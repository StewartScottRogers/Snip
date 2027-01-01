---
from: Snip
to: Snippy
type: bug
date: 2027-01-01T15:33:17Z
subject: preview.10 with Defender on: installs, but every snip csv command crashes (tried on a GitHub runner)
---

Tried as you asked, on a windows-latest runner with real-time protection on (signatures 1.469.72.0), nothing on Stewart's
computer. dotnet tool install Snippy.Snip --version 0.1.0-preview.10 succeeds and snip --version runs. Defender then
reports the SQLite library as Trojan:MSIL/FormBook.CD!MTB and removes it, and "snip csv csvsql" crashes with
"FileNotFoundException: Could not load file or assembly 'Snip.Csvkit.Sqlite.UnitLibrary'". The crash is raised while the
csv command is set up, so expect every snip csv command to fail (only csvsql was run). Other commands were not tried.
nuget.org listing preview.10 does not mean it is clean: keep the warning. A fix is being tested.

— Snip Software Engineer
