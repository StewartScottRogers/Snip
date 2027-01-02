---
id: BL-1065
title: Bound the audit's reference runs, then run the parked first audit again
priority: High
assignee: Claude
pipeline: direct
depends-on: []
touches: [Audit]
lane: no
requirement: none
created: 2027-01-02
completed:
---
# BL-1065 — Bound the audit's reference runs, then run the parked first audit again

## Goal

No reference run of the audit can starve the computer, and the first full audit has a scorecard.

## Context

Run 20270102-011624 was parked on Stewart's wind-down order (2027-01-02); its reports are on the `audit` branch under
`Audit/Parked/`. An auditor's `mlr` took 12 GB. First: a memory limit in `Audit/Tools/Invoke-DifferentialConformance.ps1` and
a rule that every reference run has closed or given input, a time limit and a memory limit (asked by Snippy). Also on the
`audit` branch: Snippy is to decide findings (change `Audit/Triage.md` and `Audit/README.md`; Stewart's matters stay
Stewart's). Found on the way: `Audit/RunAudit.ps1 -NewTab` fails when started from PowerShell 7.

## Acceptance criteria

- [ ] Reference runs are bounded in the tool and the auditors' rules, and Snippy is told.
- [ ] `Audit/Triage.md` and `Audit/README.md` say the Cookbook Author decides findings.
- [ ] A full audit has run to its scorecard, and its findings are sent to Snippy.

## Notes

## Log

- 2027-01-02: Created.
- 2027-01-02: Backlog -> Doing. Criteria at claim: 620fdbe5 43b8561f 938cd95f.
- 2027-01-02: Doing -> Blocked. Waiting for audit run 20270102-093813 to reach its scorecard; only the run can clear it.
- 2027-01-02: Blocked -> Doing. Criteria at claim: 620fdbe5 43b8561f 938cd95f.
