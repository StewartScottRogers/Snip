---
id: BL-288
title: Wire eza's --git, --git-repos, --git-repos-no-status and --git-ignore into snip list
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-097]
touches: [Original/Eza/Snip.Eza.UnitLibrary/Listing, Original/Eza/Snip.Eza.UnitLibrary/Settings, Original/Eza/Snip.Eza.UnitTests, Original/Eza/Snip.Eza.UnitLibrary/EzaAiHelp.cs, Original/Eza/Snip.Eza.UnitLibrary/CLAUDE.md, Conformance/Eza/Snip.Conformance.Eza.IntegrationTests/EzaDifferentialTests.cs, Documentation/Product/Upstreams/Eza.md, Documentation/Planning/Decisions/ADR-0203-snip-list-s-git-columns-follow-the-arguments-repositories-as-eza-s-do.md]
requirement: none
created: 2026-12-18
completed: 2026-12-22
---
# BL-288 — Wire eza's --git, --git-repos, --git-repos-no-status and --git-ignore into snip list

## Goal

snip list --git, --git-repos, --git-repos-no-status, --git-ignore and EZA_OVERRIDE_GIT behave as eza 0.23.5 does, using Snip.Eza.Git.

## Context

eza is EUPL-1.2 (Documentation/Product/Upstreams/Eza.md): never read eza's or exa's source; measure the pinned eza 0.23.5 binary (Get-UpstreamBinaries.ps1) and read its documentation only. BL-097 wired snip list (Original/Eza/Snip.Eza.UnitLibrary: EzaCommand, Settings/, Listing/); until this task lands the options below answer through Settings/EzaUnportedOptions.cs (exit 2, 'snip list: --X is not yet ported from eza.'). Snip.Eza.Git already computes the status letters (GitRepositoryStatus) and repository summaries (GitRepositorySummaryReader); ListedEntry.GitStatus and GitRepository take painted cells, and EzaEntryFilter takes an isGitIgnored callback (EzaListingWriter.IsGitIgnored answers false today). Measure each column's colours (ga, gm, gd, gv, gt, gi, gc, Gm, Go, Gc, Gd) and the column's absence outside a repository from the binary.

## Acceptance criteria

- [x] The four options are removed from EzaUnportedOptions, and unit tests over temporary git repositories pin the --git column, the --git-repos and --git-repos-no-status columns, --git-ignore's filtering and --no-git, as measured.
- [x] snip --ai-help lists them among the options that work.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Eza.UnitLibrary passes every gate.

## Notes

- Touches widened: the AI help the criteria name is in EzaAiHelp.cs, and the differential cases, Eza.md, the project notes and ADR-0203 record what was measured. No task in Doing names them.
- Delivered in Listing/EzaGit*: which repositories answer (EzaGitRepositories, EzaGitRepositoryDiscovery), the columns per listing (EzaGitColumns), their colours (EzaGitCells) and the --git-ignore filter (EzaGitIgnoreSource). Measured on the Windows and Linux builds; the rules are in ADR-0203.
- Filed: BL-571 (states where Snip.Eza.Git computes another status than eza) and BL-572 (-R -L under a longer path).

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: fda1529a f7ed290f ade92053.
- 2026-12-22: Doing -> Done. snip list --git, --git-repos, --git-repos-no-status and --git-ignore work by eza 0.23.5's measured rules; remaining status differences are BL-571 and BL-572
