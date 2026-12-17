---
id: BL-102
title: Compute eza's --git file and directory status in Snip.Eza.Git
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-104, BL-101]
touches: [Original/Eza/Snip.Eza.Git.UnitLibrary/Status, Original/Eza/Snip.Eza.Git.UnitTests/Status, Original/Eza/Snip.Eza.Git.UnitLibrary/Snip.Eza.Git.UnitLibrary.csproj]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-102 — Compute eza's --git file and directory status in Snip.Eza.Git

## Goal

Snip.Eza.Git gives each entry eza 0.23.5's two-character --git status (staged, then unstaged) and each directory the aggregated status eza shows, and no column outside a repository.

## Context

eza is EUPL-1.2 (Documentation/Product/Upstreams/Eza.md, BL-023): never read eza's or exa's source; work only from the pinned eza 0.23.5 binary's behaviour and its documentation. The binary decides the right answer (ADR-0002); measure before pinning output. BCL only: no git library and no git child process. Tests build repositories in a temporary directory by writing .git files directly, so they stay unit tests (System.IO.Compression.ZLibStream writes and reads zlib). Split from BL-093.

Builds on BL-104 (HEAD tree) and BL-101 (index). Put the code in Status/ and its tests in the test project's Status/. Staged column: HEAD tree vs index; unstaged column: index vs working tree (compare size and mtime from the index first, hash the file as a blob only when they differ; no CRLF filters). Ignored files use Shared/Ignore's Snip.Ignore (IgnoreDirectory: .gitignore, .git/info/exclude, global excludes) - add the ProjectReference to the csproj, which this task touches. --git-ignore filtering itself belongs to Snip.Eza.Sorting; expose the ignore check it needs.

Measured on 2026-12-17 with the pinned eza 0.23.5 (eza.exe, Windows x64, `[+git]`) for BL-093, `-l --git --no-time --no-user --no-filesize --no-permissions`, from Git Bash with MSYS_NO_PATHCONV=1, fixture repositories built with git in a temporary directory:
- unmodified "--"; modified in the working tree "-M"; untracked "-N"; deleted from the working tree is not listed; staged new "N-"; staged modified then modified again "MM"; staged deletion that is still on disk as untracked "DN"; ignored "-I"; the .git folder itself "-I" (shown with -a).
- Renames are not detected: git mv ren.txt ren2.txt shows ren2.txt as "N-".
- Conflicted (merge conflict, index stages 1-3): "-U".
- Directories aggregate the files under them, per column: md (M + D) "-M"; dn (D + N) "-N"; nm (M + N) "-N"; sm (staged M + staged D) "M-"; mi (staged new .gitignore, modified x, ignored z.i) "NM"; a directory holding only ignored files "--"; an ignored directory "-I", and files inside it "-I"; a clean directory "--"; nested dirty d/dirty (M + N) makes d "-N". So per column N outranks M outranks D, and I does not aggregate; measure T (type change) and U against the others before pinning their rank (type change: commit a symlink, mode 120000, with git update-index --cacheinfo, then replace it with a regular file).
- Colours with --color=always: "-" is ESC[1;90m, N ESC[32m, M ESC[34m, D ESC[31m, I ESC[2m; each character is coloured on its own and reset with ESC[0m (e.g. ESC[1;90m-ESC[0mESC[32mNESC[0m). Measure T, R and U colours if this library owns colours; otherwise leave them to Snip.Eza.Render.
- Outside a repository, eza -l --git prints no git column at all (and listing directories that are not repositories from inside none prints none); inside a repository listing a file of it prints the column.

## Acceptance criteria

- [x] Each file gets eza's two-character status (staged and unstaged: new, modified, deleted, renamed, type change, ignored, conflicted, unmodified) as measured from eza 0.23.5 on fixture repositories.
- [x] Directories get the aggregated status eza shows, measured as above.
- [x] Outside a repository the columns are what eza prints there (measured).
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Eza.Git.UnitLibrary passes every gate.

## Notes

- Delivered in Snip.Eza.Git.UnitLibrary/Status: GitStatusCode, GitStatus (Text, Letter, Combine), GitRepositoryStatus (Open, StatusOf, IsIgnored - the check Snip.Eza.Sorting needs for --git-ignore), and internal GitHeadIndexComparer, GitIndexWorkTreeComparer, GitIgnoreCheck. Decisions recorded in ADR-0059.
- Measured on 2026-12-17 with the pinned eza 0.23.5 beyond the Context: unstaged rank N > M > D > T > U (M+T "-M", D+T "-D", U+D "-D", T+U "-T", N+U with staged N "NN", only U "-U", only D "-D"); staged rank N > M > D > T (N+M "N-", M+T "M-", N+D "N-", D+T "D-"); staged type change "T-". Colours: T is ESC[35m, U is ESC[31m; with --color=always a staged letter runs straight into the next colour (ESC[32mNESC[1;90m-ESC[0m), not reset per character as the Context says. Colours are left to Snip.Eza.Render. R is never shown, since renames are not detected (renamed file "N-").
- Conflicts were built for measurement with git update-index --index-info (stages 1-3), because this lane's hooks refuse git checkout and git merge.
- Defaults taken: a path outside the work tree is "--"; a submodule (mode 160000) is clean while its directory exists, else D; a symbolic link checked out as a plain file holding its target (core.symlinks false) is unchanged; the executable bit is not compared in the unstaged column. A Linux git with core.symlinks or core.fileMode true can differ (ADR-0059).
- Outside a repository GitRepositoryStatus.Open returns null, so the caller prints no column (criterion 3, as measured).
- Platform: tests write files and symbolic links only in a temporary directory (as Snip.Walk.UnitTests already does on all three platforms); the UNC outside-path case falls outside the tree on every platform.
- Measure-CodeQuality.ps1 -Library Snip.Eza.Git.UnitLibrary: 0 failing members (two comparers split for complexity). dotnet build clean, fast tests green (Snip.Eza.Git.UnitTests 113).

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 2b263f57 746be0dd 07d0d746 96d7f967.
- 2026-12-17: Doing -> Done. Snip.Eza.Git gives each file and directory eza 0.23.5's measured --git status, and none outside a repository
