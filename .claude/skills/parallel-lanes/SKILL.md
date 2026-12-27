---
name: parallel-lanes
description: Runs several board tasks at once with Claude's own subagents, each in its own git worktree - claiming, briefing, testing, integrating, showing the lanes on the board page and merging - and sets up or retires a computer for Snip work. Use when asked to work tasks in parallel, start or refill lanes, start work on a new computer, make or clear test folders, or check whether a computer can be retired.
---
# Parallel lanes

Everything here works from any clone, in any folder, on Windows, Linux and macOS: the scripts find the checkout themselves
(`LanePaths.ps1`). Folders beside the checkout are disposable and can be made again: `<checkout>.lanes` holds the worktrees,
`<checkout>.scratch` the test folders. Run the scripts with `powershell -NoProfile -ExecutionPolicy Bypass -File <script>`
(`pwsh` off Windows). Each script's first lines give its options and exit codes.

## Start on a computer
1. `gh auth status`; if signed out, ask Stewart to run `gh auth login`, then `gh auth setup-git`. `git config user.name` and
   `user.email` must be set; ask for them, never guess.
2. `git switch work/dark-factory` in the main checkout. A clone starts on `master`, and the board moves on `work/dark-factory`.
3. `Get-UpstreamBinaries.ps1` fetches the pinned upstream programs the differential tests compare with.
4. Only one computer runs lanes at a time, or two would claim the same tasks. Look at `Tasks/Doing` and the board page first.

## Run lanes
1. `Claim-Lane.ps1 -Lane <n> [-Task BL-###]` claims a task, pushes the claim, makes the lane when it is missing, and makes the task's test folder.
   Stewart watches the board all the time, so it must show every change at once (2026-12-23): commit any other board change by itself
   and run `Push-Board.ps1` in the same step, before briefing a subagent or anything else. It waits for no lane. Run one of these at a time.
2. Start one general-purpose subagent for the lane. Name its worktree, branch and task, tell it to read `subagent-brief.md` here in
   full, and add what it cannot know: which running tasks touch nearby files, the security cases to cover, and its ADR number.
   Hand out ADR numbers yourself, so that two lanes never pick the same one.
3. Keep `Publish-Lanes.ps1` running in the background, so the live board page shows the lanes. Create the file `stop-lane-status`
   in the lanes folder to end it. Never run it beside `RunDarkFactory`, which writes the same page. The page names the model the launcher
   set; give `-Model` when the session or its subagents run on another one.
4. When a lane finishes, refill it before anything else (Stewart, 2026-12-23): claim, then start its subagent; merges, clean-up and
   summaries come after. Keep `Wait-FreeLane.ps1 -Lanes 1,2,3` (the lanes in use) running in the background, which wakes the session when a
   lane is empty, and start it again after each refill. Then read the report fully and run `Clear-Scratch.ps1 -Delete`. Move new Low tasks to `Deferred`,
   and archive `Done` once it holds more than 20.
   Claim only into a lane whose subagent has reported: a lane is "empty" as soon as its task leaves `Doing`, and `Claim-Lane.ps1`
   refuses only uncommitted or unpushed work, so it can switch the branch under an agent that is still working.
5. Start with one lane for every three logical processors and sample the load before adding more. A saturated processor makes
   tests with a time limit fail.

## Merge to `master`
`CLAUDE.md` says when this needs no confirmation. Push the candidate to `feature/merge-candidate-<sha>`, because a newer push to
`work/dark-factory` cancels that branch's runs. Then check, for that exact commit:
- every Windows and Linux job of the CI and Integration tests runs passed. The last job, `Quality gates`, starts only after its shards,
  so look again once the others are done;
- the Integration logs hold no failed test, since that workflow can be green with failures;
- `dotnet format --no-restore --verify-no-changes` passes on the whole solution;
- `git merge-tree --write-tree origin/master <sha>` gives the commit's own tree, and nothing under `Audit/` changed.

## Test folders
`<checkout>.scratch` is Claude's to use without asking (Stewart, 2026-12-23). `New-Scratch.ps1 -Name <task ID>` makes a folder with a
marker file. Only `Clear-Scratch.ps1 -Delete` deletes whole folders: those of finished tasks and those over seven days old, never one of
a running task or without its marker, and it never follows a link. Without `-Delete` it only shows what it would do. The approval
covers no other folder.

## Before a reboot
1. Tell Stewart at once which lanes are still working, and claim, refill and start nothing more. A fault found now becomes a task.
2. Report each lane that finishes, and at least every half hour in between, with what the reboot still waits for. A background timer
   wakes the session when nothing finishes.
3. Once every lane has pushed: push the board, create `stop-lane-status` so the board page says the lanes ended, stop the containers and
   background commands the session started, and check that no worktree holds uncommitted or unpushed work (`Test-Retirement.ps1`).
4. Say in ASCII art that it is safe to reboot or exit (Stewart, 2026-12-24), and below it what comes first afterwards. Stewart restarts the computer: never do it for them unasked.
5. If Stewart cannot wait, commit each lane's unfinished work to its own branch and push that branch, so nothing is lost.

## Retire a computer
1. Let the lanes finish, or move their tasks back to `Backlog`, and push.
2. `Test-Retirement.ps1` lists what exists only there: uncommitted files, unpushed commits, stashes, running tasks, personal settings,
   Claude's memory and other folders. It changes nothing. Deal with each line, and ask Stewart before deleting anything.
3. When it finds nothing, sign out: `gh auth logout`, and `/logout` in Claude.

## Change these scripts
Run `Test-LaneScripts.ps1` on Windows and on Linux (the `mcr.microsoft.com/dotnet/sdk` image has `pwsh`). It works on a stand-in
repository, so it is safe beside running lanes. CI does not run it.
