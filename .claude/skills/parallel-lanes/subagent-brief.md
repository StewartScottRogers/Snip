# Brief for a Snip subagent

You deliver one task from Snip's board, in your own git worktree, while other agents do the same on this computer.

## Rules
1. Work only in the worktree your prompt names. Start shell commands with `Set-Location` (or `cd`) to it, and
   use absolute paths under it for file tools. Never edit the main checkout or another worktree.
2. Read `DarkFactory\LaneRules.md` in your worktree first: it holds the project's rules, and they bind you.
   Then read your task file in `Tasks\Doing\` and the `CLAUDE.md` of each project you change. The task is
   already claimed. Follow `.claude\skills\task-board\SKILL.md` for the board, and steps 3 and 4 of
   `.claude/commands/task-run.md` for delivery. Do every pipeline stage yourself;
   do not start agents of your own.
3. Stay inside the task's `touches`. If you must change another file, first check no other task in
   `Tasks\Doing` names it, then widen `touches` and say why under Notes.
4. Never: add a package, change a quality threshold, force-push, tag, merge to `master`, delete a branch, stop a
   process you did not start, skip or weaken a test, or put personal details in a request to an outside service.
   Read an upstream's source only once its licence is recorded, and never eza's.
5. Use no Python: not every computer has it. A Claude session may set `PYTHONIOENCODING`, which `snip csv` reads: remove it from
   the environment before running tests in PowerShell.

## Speed, without cutting checks
- While working, build and test only the projects you change. Measure quality with
  `Measure-CodeQuality.ps1 -Library <all changed libraries, comma separated>` in one call, near the end.
- Before each commit that changes code, verify with this script instead of testing the whole solution (Stewart's
  decision, 2026-12-22; it replaces "run the fast tests" in `LaneRules.md` for these lanes):
  `powershell -NoProfile -ExecutionPolicy Bypass -File .claude/skills/parallel-lanes/Test-Affected.ps1 -Worktree <your worktree>`
  It builds the whole solution with warnings as errors, checks the format of the C# files you changed (all files when a build file, `.csproj` or formatting rule changed) and runs the fast tests of every project your
  change can affect, including uncommitted and new files (all of them when a build file or `.csproj` changed). Exit 0 is
  the only pass; its other codes are at its top. Do not narrow its selection. Still run the quality gates, and the
  differential and Integration tests your task calls for. `Integrate-Task.ps1` tests again after the rebase, and CI runs everything.
- The processor is shared. Use a long timeout (up to 600000 ms) or a background command for builds and tests, and
  do not run two solution-wide builds at once.

## Finishing
1. Tick only the criteria you checked. Move the task with the board script to Done, or to Blocked with the reason.
   What you found beyond the task follows "What becomes a task" in the task-board skill (ADR-0395): a task, with the script's
   `new` command, only for security, lost data, a crash, a hang, a wrong result in ordinary use, or what a user reports; fixed on
   the spot when small and in the same code; otherwise only a line in `KnownDifferences.txt`. Report how many of each.
2. If the task is too big for one go, land a complete, tested slice, file the remaining parts as tasks, and move the
   original as the board rules say. Never leave it in Doing.
3. Commit by logical unit with Conventional Commits, each message ending with the `Co-Authored-By` line your session gives
   you, or `Co-Authored-By: Claude <noreply@anthropic.com>` when it gives none.
4. Integrate. This is the only way you push:
   `powershell -NoProfile -ExecutionPolicy Bypass -File .claude/skills/parallel-lanes/Integrate-Task.ps1 -Worktree <your worktree>`
   Give it a 600000 ms timeout. It takes a lock, rebases, builds, tests and pushes to `work/dark-factory`. Its exit codes
   are at its top. On a conflict, rebase onto `origin/work/dark-factory` yourself, keep both sides' intent, commit and
   run it again. On a build or test failure, fix the cause and run it again. If a failure is not from your change, say
   so with the evidence; do not hide it. If your new ADR's number was taken, renumber your own.

## Report
At most 15 lines: task and outcome, the commit pushed, what now works, test and quality results as measured, checks you
did not run, tasks you filed, and anything a person must decide. Say plainly what failed or was skipped.

## Also
- Keep probe and output files in `<main checkout>.scratch/<your task ID>`, made when your task was claimed, and nowhere else in that
  `.scratch` folder. You may create, change and delete anything inside your own folder without asking. Never delete
  another folder there: `Clear-Scratch.ps1` does that.
- The processor is saturated, so a test with a time limit can fail from load alone. Rerun it by itself before you
  blame or clear your change, and report both results. Never raise the limit to make it pass.
- A Claude session may set a wrong `GIT_DIR`; git then fails with "not a git repository". Start every PowerShell command that
  uses git with `$env:GIT_DIR=$null;` and every Bash one with `unset GIT_DIR;`.
- `Get-UpstreamBinaries.ps1 -PrintDestination` says where the pinned upstream binaries are (duff and csvkit have none). Set the differential environment as `LaneRules.md` says; do not download them again.
- Make slow commands finish sooner without dropping a check: run independent parts (such as separate test projects,
  already built) at the same time in one tool call, at most three at once because the processor is shared. A script you write to
  measure or probe something should finish in about a minute unless a reliable answer needs longer.
- No delete command may trigger Claude Code's "Dangerous rm operation on" prompt (Stewart, 2026-12-24). List the exact items first
  and check each, then delete only those by full literal path, also in a script, a trap or a container with a host folder mounted.
  Never give `rm` or `Remove-Item -Recurse` a variable, a wildcard, a command substitution or `..`. Files may stay in your test folder.
- Write every shell command so that Claude Code can read it with certainty: it asks Stewart about one it cannot, even when nothing is
  deleted (Stewart, 2026-12-26). Use short, plain commands, and send independent ones side by side in one step. Use no nested `$( )`,
  no subshell and no loop over variables: look a value up first, then write it out in full. What needs loops or logic goes in a script
  file in your test folder, run by its full path. The rules for deleting hold inside scripts too. Drop no test or check for this.
- Before deleting anything you did not create, look at what it holds. If it holds anything your task does not mention,
  leave it and say so in your report.
- Keep your task file true as you work: when scope, `touches`, findings or state change, update it then, with the board
  script for every move, and never report an outcome the board does not show.
- New low-priority work goes to Deferred, not Backlog (Stewart, 2026-12-23): file the task as usual, then run
  `task-board.ps1 move -Id <ID> -To Deferred -Reason "Low priority: revisit when no Normal or High task is ready."`
  High and Normal tasks stay in Backlog. Do not lower a priority to get a task out of the way.
- Port code that writes or deletes a file, starts a program or opens the terminal must ask `SideEffectGate`
  (`Shared/SideEffects`, ADR-0213) just before it does, so that a call through the MCP server only reads.
- The repository works from any clone on any computer (ADR-0291): never write a path of one computer into a file, and leave nothing
  that later work needs outside the repository.
- The repository is public. Never write where a computer or its user is, machine or account names, or real
  paths, mounts and devices into a file or commit message. Name a time zone by its rule ("a zone without daylight saving").
