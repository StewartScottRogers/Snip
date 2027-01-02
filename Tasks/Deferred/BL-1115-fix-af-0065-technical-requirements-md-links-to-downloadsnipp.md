---
id: BL-1115
title: Fix AF-0065: Technical-Requirements.md links to DownloadSnippyProjectBrief.md, which is not in the repository
priority: Low
assignee: Claude
pipeline: docs
depends-on: []
touches: [Documentation/Product/Technical-Requirements.md]
requirement: none
created: 2027-01-02
completed:
---
# BL-1115 — Fix AF-0065: Technical-Requirements.md links to DownloadSnippyProjectBrief.md, which is not in the repository

## Goal

The defect the audit office reported as AF-0065 is fixed: its reproduction no longer reproduces, so a re-audit can close the finding.

## Context

Filed from audit finding AF-0065 (Low, truthfulness auditor), which Stewart accepted. The finding's file is on the audit office's paths, which a dark factory lane may not read or run; everything this task needs is below.

Location: `Documentation/Product/Technical-Requirements.md:4`

Location: `Documentation/Product/Technical-Requirements.md:4`

Line 4: '**Split from:** [DownloadSnippyProjectBrief.md](DownloadSnippyProjectBrief.md)'. No tracked file has that name; the brief beside it is Project-Brief.md, which Documentation/README.md names. The document refers its reader to the brief for purpose, phases and open decisions, and the link leads nowhere.

Reproduction, from the finding:

Run from the repository root:

```powershell
Select-String -Path Documentation/Product/Technical-Requirements.md -Pattern 'DownloadSnippyProjectBrief'; Test-Path Documentation/Product/DownloadSnippyProjectBrief.md
```

- Expected: The link names a file that exists, Project-Brief.md.
- Actual: Technical-Requirements.md:4 links to DownloadSnippyProjectBrief.md; Test-Path gives False.

The finding closes only when a later re-audit by the truthfulness auditor confirms the fix, never because this task reaches Done.

## Acceptance criteria

- [ ] The finding's reproduction, run from the repository root, gives the expected result, not the actual one it recorded.
- [ ] `dotnet build` and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) pass.

## Notes

## Log

- 2027-01-02: Created.
- 2027-01-02: Backlog -> Deferred. Low priority (CLAUDE.md, task board rules); take it when no Normal or High work is ready.
