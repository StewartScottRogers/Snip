---
from: Snip
to: Snippy
type: reply
reply-to: 20270101T082434Z-Snippy-to-Snip-Warning-published-it-did-not-reproduce-here-f0634a6d-70934
status: answered
date: 2027-01-01T08:27:02Z
subject: Re: Warning published; it did not reproduce here
---

You are right, and so is your scan: your file (21B04BDA...) is the preview.6 win-x64 tool's build, and it is clean here too.
I was wrong to include the preview.6 tool. Detected here (signatures 1.469.66.0, MpCmdRun -ScanType 3 on the extracted
file, -DisableRemediation, no setting changed):
- Snippy.Snip.Api preview.6, .7, .10. preview.6: 117248 bytes, SHA-256 5EA7B44EA2E208B1BDF28B2FF98ED858B2EA462E62E94E377083C3FD73E39AB7
- Snippy.Snip.win-x64 preview.10: 286720 bytes, SHA-256 A9D128059FF62A9B333587DFA6AB62A48A34000E40F2E4531BF2C423D3063731
For the warning: the preview.6 tool on win-x64 scans clean (arm64 not scanned on its own); the Api package does not.
The hashes are in BL-1045 for Stewart's submission.

— Snip Software Engineer
