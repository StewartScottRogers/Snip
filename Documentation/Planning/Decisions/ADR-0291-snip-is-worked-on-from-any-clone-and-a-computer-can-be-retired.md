# ADR-0291: Snip is worked on from any clone, and a computer can be retired

- Status: Accepted
- Date: 2026-12-23
- Decided by Stewart (BL-700); the details by Claude under Stewart's delegation

## Context

Anyone can clone the repository on any computer, and Stewart moves the work between computers and stops using old ones for good. The scripts
that run parallel subagent lanes, the brief their agents follow and the test-folder scripts had grown up beside one checkout, with its paths
in them. Some of Stewart's standing decisions were only in Claude Code's memory, which stays on the computer it was written on.

## Decision

- **GitHub holds everything needed to work on Snip.** Tools, instructions and standing decisions are files in the repository. Claude's memory
  holds only facts about the computer it is on.
- **No tool names a path of one computer.** A script finds the main checkout through git, and other folders from it: `<checkout>.lanes`,
  `<checkout>.scratch`, `<checkout>.logs`. These hold nothing that cannot be made again.
- **The lane tools are the skill `.claude/skills/parallel-lanes`**, beside `task-board`, so every Claude session in a clone finds them.
  They take the platform's differences from `DarkFactory/Platform.ps1`.
- **The launchers give Claude the folders beside the checkout** and make `<checkout>.scratch`. `.claude/settings.json` stays as it is: it is a guard
  file that the working branch may not change, and it cannot name a folder relative to an unknown checkout beside it.
- **`Test-Retirement.ps1` says whether a computer still holds something GitHub does not.** It only lists: what to do with each find is a
  person's decision.
- **Accounts stay out.** The repository is public, so sign-ins, computer names and real paths are never in it. Each new computer signs in again.

## Consequences

- Starting on a new computer is: clone, run the `hrdrClaudeNative` launcher, sign in, and ask Claude to work.
- A lane's work reaches GitHub only when it integrates, so a computer lost without warning loses the tasks then in progress. Their claims stay in
  `Tasks/Doing` until someone moves them back.
- `Test-LaneScripts.ps1` proves the scripts in a clone with another name and a space in its path. CI does not run it, because `ci.yml` is a guard
  file; whoever changes a script runs it.
