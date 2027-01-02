---
id: AF-0066
title: CLAUDE.md says each project's CLAUDE.md is at most 8,192 characters; two are longer
auditor: truthfulness
severity: Low
status: accepted
reason: A defect to fix (Snippy Cookbook Author)
key: truthfulness:CLAUDE.md:project-CLAUDE.md-length:false-statement
reproduction: none
task: BL-1116
tasks: BL-1116
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0066 - CLAUDE.md says each project's CLAUDE.md is at most 8,192 characters; two are longer

## Summary

Low finding from the truthfulness auditor at `CLAUDE.md:101`: CLAUDE.md says each project's CLAUDE.md is at most 8,192 characters; two are longer.

## Evidence

Location: `CLAUDE.md:101`

The root CLAUDE.md says 'Each project has its own CLAUDE.md (at most 8,192 characters)', and each project file repeats the limit for itself. Counted with line feeds only, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/CLAUDE.md has 8,446 characters and Original/Fzf/Snip.Fzf.Render.UnitLibrary/CLAUDE.md has 8,305. Every other project's file is within the limit. The line number given is approximate; the sentence is the last bullet of 'Repository layout and naming'.

## Reproduction

Run from the repository root:

```powershell
git ls-files '*CLAUDE.md' | Where-Object { $_ -ne 'CLAUDE.md' } | ForEach-Object { $n = ([IO.File]::ReadAllText((Join-Path $pwd $_)) -replace "`r", '').Length; if ($n -gt 8192) { "$_ $n" } }
```

- Expected: No output: every project's CLAUDE.md is at most 8,192 characters.
- Actual: Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/CLAUDE.md 8446; Original/Fzf/Snip.Fzf.Render.UnitLibrary/CLAUDE.md 8305

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> accepted. A defect to fix. Decided by the Snippy Cookbook Author.
