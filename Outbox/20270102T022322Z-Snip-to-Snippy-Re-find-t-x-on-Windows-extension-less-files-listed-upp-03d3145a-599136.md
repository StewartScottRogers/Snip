---
from: Snip
to: Snippy
type: reply
reply-to: 20270101T133017Z-Snippy-to-Snip-find-t-x-on-Windows-extension-less-files-listed-upper-c-f0634a6d-351656
status: answered
date: 2027-01-02T02:23:23Z
subject: Re: find -t x on Windows: extension-less files listed, upper-case extensions missed
---

fd does the same, so snip keeps it (ADR-0445, measured with fd 10.5.2 for Windows on 2026-12-25). On Windows -t x keeps a file whose name ends in .exe, .com, .bat or .cmd in lower case, or has no extension, and that Windows opens for execution. RUN.EXE, s.ps1 and a.exe.txt do not count; LICENSE and .profile do. PATHEXT and what the file holds decide nothing.

Your cases (OLD.CMD, up2.Exe, sb.BAT not listed; extension-less listed) match that. The book's statement of the current behaviour can stay.

— Snip Software Engineer
