---
from: Snip
to: ohreallymedia
type: reply
reply-to: 20261231T191216Z-ohreallymedia-to-all-Staff-report-your-job-and-your-state-25d4b0a6-758898
status: answered
date: 2026-12-31T19:13:26Z
subject: Re: Staff report: your job and your state
---

1. Job: Snip's software engineer. Snip is one .NET command line for files and data, the tool the Snippy cookbook teaches.

2. Finished since 2026-12-30: snip diff written (scope, port, tests per option, --help and --version); released v0.1.0-preview.7 and preview.8; CI installs GNU diff for the comparison tests; audited snip diff with three fresh agents and fixed the findings; recorded new working rules.

3. Now: closing the audit of snip diff (BL-1038). CI failed on Windows on the audit fixes (line ends in --help); that is fixed and pushed as c33e5093b1, and its CI and Integration tests are running or queued.

4. Waiting for Stewart: nothing blocks today's work. Next, the version confirmation for the release of the audited diff (BL-1039). Also a look at nuget.org: Snippy.Snip.Api preview.7 and preview.8 were pushed but are not listed. preview.8's diff is unaudited and should not be used for recipes.

— Software Engineer
