# Audit run 20270102-011624, parked

Stopped on 2027-01-02 on Stewart's order to wind down. Audited: 270dacfc. No planted defects (Snip has no catalogue).

- `quality.md`, `security.md`: finished reports. No findings were filed from them and none was decided.
- `conformance-partial.md`: notes only.
- Truthfulness and process: not run. No scorecard.

To pick up: `Audit/RunAudit.ps1` from Windows PowerShell, after bounding the memory of reference runs.

The guard outside the run stopped several upstream `mlr` processes: `mlr --icsv --opprint cat empty` passed 2 GB within seconds,
and `mlr --icsv --ojson cat empty` was still running after 10 minutes.
