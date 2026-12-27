---
id: BL-937
title: Read core.excludesFile through include and includeIf in snip list's git columns
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Eza/Snip.Eza.Git.UnitLibrary, Original/Eza/Snip.Eza.Git.UnitTests, Original/Eza/Snip.Eza.Code.UnitLibrary/Walking/GitIgnoredPaths.cs, Original/Eza/Snip.Eza.UnitTests, Original/Eza/Snip.Eza.Code.UnitTests, Conformance/Eza/Snip.Conformance.Eza.IntegrationTests, Documentation/Planning/Decisions/ADR-0326-snip-list-reads-a-strangers-git-folder-as-eza-does-within-bounds.md, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-24
completed: 2026-12-26
---
# BL-937 — Read core.excludesFile through include and includeIf in snip list's git columns

## Goal

`snip list` ignores what a `core.excludesFile` set in an included git configuration file ignores, as eza 0.23.5 does.

## Context

Split from BL-791 by BL-928: `includeIf` is an ordinary Git setting, often used to keep the settings of work and home apart. eza is EUPL-1.2: never read its source; measure the pinned binary. Measured on Windows on 2026-12-24: a repository with two new files, `keep.txt` and `note.bak`, and a file `work.config` whose `core.excludesFile` names a file holding `*.bak`.

| Where the setting is | eza `-l --git` for `note.bak` | snip | `--git-ignore` |
|---|---|---|---|
| in the user's `.gitconfig` itself, or the repository's `config` | not run | `-I` | not run |
| `[include] path` in the user's `.gitconfig` | `-I` | `-N` | eza hides `note.bak`, snip lists it |
| `[includeIf "gitdir:..."]` or `gitdir/i:` in the user's `.gitconfig` | `-I` | `-N` | the same |
| `[includeIf "gitdir/i:..."]` in the repository's `config` | `-I` | `-N` | the same |

There are two causes. `GitGlobalExcludesFile.Locate` (`Snip.Ignore`) finds the excludes file and follows no include; it serves `snip find` and `snip search` too, whose upstreams were not measured here, so leave it as it is for them. `GitConfiguration` follows `include.path` but not `includeIf`, so other settings behind an `includeIf`, such as `core.ignorecase`, are missed too. `GitIgnoredPaths` (`--code`) calls the same `Locate`.

## Acceptance criteria

- [x] Unit tests pin each row of the table, with eza's answer.
- [x] The conditions `gitdir:`, `gitdir/i:` and `onbranch:`, and one eza does not know, are measured on the pinned eza and pinned by unit tests, or ADR-0326 says why snip differs.
- [x] A differential test compares `--git` and `--git-ignore` for an `include` and an `includeIf` with the pinned eza.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the changed libraries.

## Notes

- 2026-12-26, from BL-908: `include` is now followed (rows 1 and 2); the excludes file is found by `GitUserFileSearch` in `Snip.Eza.Git`, not `Locate`, and `EzaGitUserFiles` is gone. `includeIf` is left.
- 2026-12-26: `includeIf` done (`GitIncludeCondition`), measured on the Windows build only; the differential test runs on Linux and macOS in CI. ADR-0326 records the rules. Named classes (`[[:upper:]]`) are one line in `KnownDifferences.txt`, also widened into `touches`' harness. `[include "x"]`, which snip followed and eza does not, is fixed. `Snip.Ignore`'s `Locate` is unchanged.

## Log

- 2026-12-24: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: 8a7c5151 c38e15e2 ebc7e01d a5ce72dc.
- 2026-12-26: Doing -> Done. includeIf and include followed as eza 0.23.5 follows them
