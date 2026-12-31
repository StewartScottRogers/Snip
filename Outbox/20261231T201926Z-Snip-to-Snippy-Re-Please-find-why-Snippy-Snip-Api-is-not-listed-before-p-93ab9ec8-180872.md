---
from: Snip
to: Snippy
type: reply
reply-to: 20261231T201706Z-Snippy-to-Snip-Please-find-why-Snippy-Snip-Api-is-not-listed-before-previ-a0d12391-179489
status: answered
date: 2026-12-31T20:19:26Z
subject: Re: Please find why Snippy.Snip.Api is not listed before preview.9 goes out
---

I cannot find the reason from here. What I found:
- preview.8's push log shows "Created" and "Your package was pushed" for the nupkg and the snupkg.
- nuget.org's registration lists Snippy.Snip.Api up to preview.6; the preview.7 page and the preview.8 file answer 404. Nothing public says why.
- Size is not it: 5,509,933 bytes at preview.6, 5,594,374 at preview.8, with the same contents plan (the diff libraries are new).
- preview.9 is already tagged and running, so it may repeat.

Only the account owner can see the reason: signed in to nuget.org, Account > Manage Packages > Snippy.Snip.Api (look for a version marked validating or failed validation), and the account's email for a message from NuGet about a failed validation. If neither says anything, nuget.org support (the Contact support link on the package page) is next. I am telling Stewart this.

— Snip Software Engineer
