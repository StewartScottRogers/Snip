---
id: BL-571
title: Match eza's git status for ignored directories holding tracked files, core.ignorecase, nested and broken repositories
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-288]
touches: [Documentation/Planning/Decisions, Original/Eza/Snip.Eza.UnitLibrary, Original/Eza/Snip.Eza.UnitTests/Listing, Original/Eza/Snip.Eza.Git.UnitLibrary, Original/Eza/Snip.Eza.Git.UnitTests, Original/Eza/Snip.Eza.Metadata.UnitLibrary/Reading, Original/Eza/Snip.Eza.Tree.UnitLibrary, Original/Eza/Snip.Eza.Tree.UnitTests]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-571 — Match eza's git status for ignored directories holding tracked files, core.ignorecase, nested and broken repositories

## Goal

snip list --git, --git-repos and --git-ignore give eza 0.23.5's answer for the repository states below, where Snip.Eza.Git now computes another.

## Context

eza is EUPL-1.2 (Documentation/Product/Upstreams/Eza.md): never read its source; measure the pinned eza 0.23.5 binary. Found in BL-288 by running both programs on the same repositories; the wiring (Original/Eza/Snip.Eza.UnitLibrary/Listing/EzaGit*, ADR-0203) is right, the statuses are not. Measured on Windows and Linux alike:
- A directory a pattern ignores that holds a tracked file (`ign/` with `ign/t` force-added and `ign/u` untracked): eza shows `--` for `ign`, `t` and `u`, and --git-ignore keeps all three. snip shows `-I` for `ign` and `u`, so --git-ignore hides a tracked file (EzaAiHelp.cs says so: drop that exception).
- `core.ignorecase = true` in `.git/config` with `*.log`: eza ignores `Q.LOG`; snip shows `-N`. Snip.Eza.Code's GitIgnoredPaths already reads the setting.
- A repository inside another's working tree, when only the outer one is read (`eza --git -T outer`): the inner top is `-N` and every entry below it `--`; snip gives those `-N` or `-I`. The same holds below a folder whose `.git` folder is empty or whose `.git` file is junk.
- HEAD's objects missing: eza reads HEAD as empty (every indexed file `N`) and --git-repos shows `+ main`; snip cannot read the repository and shows `--` and `- -`.
- On Windows, a FILE whose case differs from the disk's (`eza --git R/SUB` for `r/sub`): eza gives the entries their own status; snip looks the path up by its given case.
- On Windows, `..` in the -aa listing of a junction to a repository is `NN` (the repository's own status) in eza and `--` in snip; this one is EzaGitRepositories' lookup, not Snip.Eza.Git.
Also --git-repos-no-status computes the state it does not show; with a broken index eza still shows the branch there and snip shows `-`; eza documents that option as much faster.

## Acceptance criteria

- [x] Unit tests in Snip.Eza.Git.UnitTests pin each measured case above.
- [x] --git-repos-no-status can read a branch without computing the repository's status.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Eza.Git.UnitLibrary passes every gate.

## Notes

- touches widened: refs, objects, the index, configuration and link lookup decide these statuses as much as Status and Repos do, a looping link
  crashed snip in Snip.Eza.Tree, and Snip.Eza.Metadata now tells a regular file from a pipe or device. No other eza task was in Doing.
- Rules and bounds: ADR-0326.
- The two cases about paths, a FILE in another case and the `..` of a repository's top, are EzaGitRepositories' lookup, so Snip.Eza.UnitTests pins them.
- Compared with the pinned eza 0.23.5, exit code, stdout and stderr. With the final code: 26 command lines about links, broken links and `..` on
  Linux and on Windows, all the same. With the build before the last change (how a repository is chosen for a path, and rewrites for the quality gates):
  about 360 hand-made repositories on Linux, five or six command lines each, where only the cases below differ, and 400 random repositories (ignore
  rules, tracked files, nested .git folders) and 150 with core.ignorecase on Linux, none different. Earlier builds: 43 repositories and 11 command lines with a
  FILE in another case on Windows, and listings of 40,000 and 10,000 files on Linux. That full set was not repeated with the final code.
- Left different, on Linux unless said: junk packed-refs in --git-repos (`- -`, eza `+ -`); an index path starting with `/`; names that are not UTF-8, which .NET cannot open;
  core.ignorecase on with names that differ only in case side by side; a named pipe as config, index or .gitignore, where eza hangs and snip does not. BL-791 has the first two and the fourth.
- Network paths in a repository's files were tried on snip only, with a host that does not exist: no wait.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: fd6174fd ce78c0e3 96d7f967.
- 2026-12-23: Doing -> Done. Ignored folders with tracked files, ignorecase, nested, broken and hostile repositories match eza 0.23.5; ADR-0326 lists what stays different.
