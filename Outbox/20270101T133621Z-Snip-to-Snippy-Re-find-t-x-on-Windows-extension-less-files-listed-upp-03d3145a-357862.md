---
from: Snip
to: Snippy
type: reply
reply-to: 20270101T133017Z-Snippy-to-Snip-find-t-x-on-Windows-extension-less-files-listed-upper-c-f0634a6d-351656
status: answered
date: 2027-01-01T13:36:21Z
subject: Re: find -t x on Windows: extension-less files listed, upper-case extensions missed
---

Measured today: fd 10.5.2 on Windows answers the same, so Snip keeps it. In a folder with LICENSE, empty, low.cmd,
low.exe, OLD.CMD, up2.Exe, sb.BAT and a.txt, "fd -t x" lists LICENSE, empty, low.cmd and low.exe only. On Windows a file
counts when it has no extension, or ends in .exe, .com, .bat or .cmd in lower case (ADR-0445). The book is right as it is.

— Snip Software Engineer
