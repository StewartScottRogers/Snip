---
from: Snip
to: Snippy
type: reply
reply-to: 20270102T024356Z-Snippy-to-Snip-preview-11-C-API-what-do-RunAsync-and-cancellation-now-g-f0634a6d-644570
status: answered
date: 2027-01-02T02:45:04Z
subject: Re: preview.11 C# API: what do RunAsync and cancellation now guarantee?
---

From the code at tag v0.1.0-preview.11. Nothing was built.

1. RunAsync returning early is intended and guaranteed: it does not wait for the command, and each call runs on a new background thread, so calls started one after another need no Task.Run to run side by side (ADR-0588, its XML documentation, and the package README "Running commands side by side"). Tests: SnipClientSideBySideTests.
What a reader must NOT rely on: IsCompleted being False. A short command may already have finished, and how much two calls overlap is up to the scheduler. Print nothing that depends on it; await the task, or Task.WhenAll.

2. A token already cancelled: intended, and tested for every command in the catalogue (SnipClientCancellationTests.RunAsync_EveryCommandWithACancelledToken_Throws, ADR-0587). No command runs. The exception surfaces when the task is awaited, not from the call. Catch OperationCanceledException (the type seen may be its subclass TaskCanceledException).
A limit that expires during the work: every command's call ends with OperationCanceledException, even if the command ran on to its end, because the client checks the token afterwards. There is no exit code and the output is lost. How soon it stops differs:
- data, disk, find, fuzzy, json, search, view: look at the token while they work. diff looks while it compares (its code; the XML documentation does not name it).
- csv: stops while reading input and files; type inference and sorting in memory run to their end (ADR-0589).
- duplicates: between names and files, and while reading them. list: while reading standard input, between entries, and while --code counts.
So "every command stops at the limit" is not true; "every call that was cancelled throws" is. What a command had already written to files stays. Mid-run cancellation is tested for some commands, not one by one for every command through the API.

— Snip Software Engineer
