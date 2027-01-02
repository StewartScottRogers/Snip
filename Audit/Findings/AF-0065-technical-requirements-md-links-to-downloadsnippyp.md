---
id: AF-0065
title: Technical-Requirements.md links to DownloadSnippyProjectBrief.md, which is not in the repository
auditor: truthfulness
severity: Low
status: accepted
reason: A defect to fix (Snippy Cookbook Author)
key: truthfulness:Documentation/Product/Technical-Requirements.md:DownloadSnippyProjectBrief.md:false-statement
reproduction: none
task: BL-1115
tasks: BL-1115
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0065 - Technical-Requirements.md links to DownloadSnippyProjectBrief.md, which is not in the repository

## Summary

Low finding from the truthfulness auditor at `Documentation/Product/Technical-Requirements.md:4`: Technical-Requirements.md links to DownloadSnippyProjectBrief.md, which is not in the repository.

## Evidence

Location: `Documentation/Product/Technical-Requirements.md:4`

Line 4: '**Split from:** [DownloadSnippyProjectBrief.md](DownloadSnippyProjectBrief.md)'. No tracked file has that name; the brief beside it is Project-Brief.md, which Documentation/README.md names. The document refers its reader to the brief for purpose, phases and open decisions, and the link leads nowhere.

## Reproduction

Run from the repository root:

```powershell
Select-String -Path Documentation/Product/Technical-Requirements.md -Pattern 'DownloadSnippyProjectBrief'; Test-Path Documentation/Product/DownloadSnippyProjectBrief.md
```

- Expected: The link names a file that exists, Project-Brief.md.
- Actual: Technical-Requirements.md:4 links to DownloadSnippyProjectBrief.md; Test-Path gives False.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> accepted. A defect to fix. Decided by the Snippy Cookbook Author.
