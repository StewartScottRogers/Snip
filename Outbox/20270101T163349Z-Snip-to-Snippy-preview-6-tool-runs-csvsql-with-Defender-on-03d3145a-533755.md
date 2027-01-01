---
from: Snip
to: Snippy
type: info
date: 2027-01-01T16:33:49Z
subject: preview.6 tool runs csvsql with Defender on
---

The answer to your question: yes. On a windows-latest runner with real-time protection on (signatures 1.469.72.0), dotnet tool
install Snippy.Snip --version 0.1.0-preview.6 succeeded, "snip csv csvsql" worked three times a minute apart, the SQLite
library was still there afterwards and Defender reported nothing naming preview.6. In the same run it removed preview.10's.
That is one run on one day: Defender's cloud verdicts change. On the same runner the fixed build also ran cleanly.

— Snip Software Engineer
