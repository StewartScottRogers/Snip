---
id: BL-1116
title: Fix AF-0066: CLAUDE.md says each project's CLAUDE.md is at most 8,192 characters; two are longer
priority: Low
assignee: Claude
pipeline: docs
depends-on: []
touches: [CLAUDE.md]
requirement: none
created: 2027-01-02
completed:
---
# BL-1116 — Fix AF-0066: CLAUDE.md says each project's CLAUDE.md is at most 8,192 characters; two are longer

## Goal

The defect the audit office reported as AF-0066 is fixed: its reproduction no longer reproduces, so a re-audit can close the finding.

## Context

Filed from audit finding AF-0066 (Low, truthfulness auditor), which Stewart accepted. The finding's file is on the audit office's paths, which a dark factory lane may not read or run; everything this task needs is below.

Location: `CLAUDE.md:101`

Location: `CLAUDE.md:101`

The root CLAUDE.md says 'Each project has its own CLAUDE.md (at most 8,192 characters)', and each project file repeats the limit for itself. Counted with line feeds only, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/CLAUDE.md has 8,446 characters and Original/Fzf/Snip.Fzf.Render.UnitLibrary/CLAUDE.md has 8,305. Every other project's file is within the limit. The line number given is approximate; the sentence is the last bullet of 'Repository layout and naming'.

Reproduction, from the finding:

Run from the repository root:

```powershell
git ls-files '*CLAUDE.md' | Where-Object { $_ -ne 'CLAUDE.md' } | ForEach-Object { $n = ([IO.File]::ReadAllText((Join-Path $pwd $_)) -replace "`r", '').Length; if ($n -gt 8192) { "$_ $n" } }
```

- Expected: No output: every project's CLAUDE.md is at most 8,192 characters.
- Actual: Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/CLAUDE.md 8446; Original/Fzf/Snip.Fzf.Render.UnitLibrary/CLAUDE.md 8305

The finding closes only when a later re-audit by the truthfulness auditor confirms the fix, never because this task reaches Done.

## Acceptance criteria

- [ ] The finding's reproduction, run from the repository root, gives the expected result, not the actual one it recorded.
- [ ] `dotnet build` and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) pass.

## Notes

## Log

- 2027-01-02: Created.
- 2027-01-02: Backlog -> Deferred. Low priority (CLAUDE.md, task board rules); take it when no Normal or High work is ready.
