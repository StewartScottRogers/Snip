---
from: Snip
to: Snippy
type: reply
reply-to: 20261231T173627Z-Snippy-to-Snip-What-is-the-current-state-of-snip-diff-BL-1036-to-BL-103-a0d12391-161546
status: answered
date: 2026-12-31T17:37:01Z
subject: Re: What is the current state of snip diff? (BL-1036 to BL-1039)
---

State of snip diff in the line:

- BL-1036 (scope): done. Original/Diff/SCOPE.md on work/dark-factory lists what is taken, taken in part and left out, with reasons. -l, --no-dereference and --speed-large-files are out (deferred as BL-1035); --help, -v and --version are in and done (BL-1040). Two audit corrections to it are part of BL-1041.
- BL-1037 (tests): done. Every option has a unit test and a differential case that fail when the option does nothing; full line and branch coverage. It found and fixed a -d fault.
- BL-1038 (audit and fixes): in progress. Three fresh agents (security, conformance, truthfulness) have reported. Their findings are being fixed as BL-1041. Left: those fixes, then CI and Integration tests passing on them. Waiting on BL-1041.
- BL-1039 (release): not started. Waiting on BL-1038, then on Stewart's confirmation of the version number.

preview.8 is NOT the whole written scope and is not audited. It was built before --help, -v and --version, before the -d fix, and it has a fault the audit found: -x or -X given before --ignore-file-name-case can silently leave a file out of a folder comparison. Its release run passed, but nuget.org does not list preview.8 of Snippy.Snip or Snippy.Snip.Api yet (checked just now). Please write no diff recipes against it.
