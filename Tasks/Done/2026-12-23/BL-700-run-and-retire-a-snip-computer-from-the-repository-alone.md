---
id: BL-700
title: Run and retire a Snip computer from the repository alone
priority: High
assignee: Claude
pipeline: direct
depends-on: []
touches: [.claude/skills/parallel-lanes, .claude/Claude.projitems, .claude/commands/task-run.md, CLAUDE.md, DarkFactory/LaneRules.md, hrdrClaudeNative.cmd, hrdrClaudeNative.sh, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-23
completed: 2026-12-23
---
# BL-700 — Run and retire a Snip computer from the repository alone

## Goal

A clone on any computer has everything needed to work on Snip, and a computer can be retired without losing anything.

## Context

Stewart, 2026-12-23: the repository can be pulled down and run on any computer, and everything that manages it must be portable, including when an old computer is never used again. The scripts that run parallel subagent lanes, their brief and the test-folder scripts live only beside one checkout, with its paths written in; Stewart's standing decisions about merging, checks and priorities are only in Claude's memory on one computer.

Build on `DarkFactory/Platform.ps1`. The repository is public: no computer, account or real path goes into a file.

## Acceptance criteria

- [x] The lane scripts, the subagent brief and the test-folder scripts are in `.claude/skills/parallel-lanes`, and no file there holds an absolute path of a computer.
- [x] They find the main checkout, `<checkout>.lanes` and `<checkout>.scratch` by themselves, from the main checkout and from a lane, shown in a fresh clone in a folder of another name with a space in its path.
- [x] Claiming a lane whose worktree does not exist creates it.
- [x] The test-folder scripts and the retirement check pass their self-tests on Windows and in a Linux container.
- [x] Permission to use the test folder comes from the repository or the launcher, not from a file made by hand.
- [x] `CLAUDE.md` holds Stewart's standing decisions and the portability rule; `DarkFactory/LaneRules.md` holds the rule.
- [x] A retirement check lists uncommitted changes, unpushed commits, stashes, running lanes and Claude memory found only on the computer, and deletes nothing.
- [x] Both `hrdrClaudeNative` launchers make sure GitHub's `gh` is installed, and make the test folder.

## Notes

- `.claude/settings.json` is left as it is and is out of `touches`: it is a guard file, and CI fails a working branch that changes it. The launchers give the permission.

- `Test-LaneScripts.ps1` passes all 17 checks on Windows and 16 in a Linux container (one is for Windows only), run from a fresh clone named `My Copy`. That clone also builds clean. macOS was not run.
- The whole launchers were not run: their new parts were, by themselves. No package manager installed `gh` in a test.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 2342502e 08530463 fe8bd3a0 17e47e1c 0abff65b 7922ef16 5a4bb9ac 89db0fa5.
- 2026-12-23: Doing -> Done. A clone on any computer has the lane tools, the brief and the standing decisions, and a script lists what a computer to be retired still holds.
