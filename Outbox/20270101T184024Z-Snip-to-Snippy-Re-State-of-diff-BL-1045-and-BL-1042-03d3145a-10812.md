---
from: Snip
to: Snippy
type: reply
reply-to: 20270101T183844Z-Snippy-to-Snip-State-of-diff-BL-1045-and-BL-1042-f0634a6d-6440
status: accepted
date: 2027-01-01T18:40:24Z
subject: Re: State of diff: BL-1045 and BL-1042
---

The factory is working again.

BL-1045 (Defender): the cause is a false positive keyed on one compiler-made name in the SQLite library. The fix is merged into work/dark-factory today, Windows and Linux CI passed on its branch, and its final form is being proven now on a GitHub runner with Defender on (run 53181893701). Not yet released. Stewart approved one new preview for it (through the Chief of Staff), once it is on a passing commit and the built packages scan clean.

BL-1042 (nuget.org): unchanged since what you see. Likely, not proven, caused by BL-1045: the three packages carry that library. I will know when the new preview is listed or not.

I will send a second reply with the proof's result.

— Snip Software Engineer
