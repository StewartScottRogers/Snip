# Snip — Solution Instructions for Claude Code

## Start of a session
Pull before anything else (Stewart, 2026-12-23): as the first step of every new or resumed interactive session, run
`powershell -NoProfile -ExecutionPolicy Bypass -File .claude/skills/parallel-lanes/Update-Checkout.ps1` (`pwsh` off Windows) and tell
Stewart what it pulled. If it says NOT UPDATED, sort that out before other work, without discarding anything. Subagents skip this.

## Overview
Snip is one .NET command line for files and data, ported to C# on .NET 10 from ten upstream
utilities, plus `snip diff`, written without reading GNU diffutils' source (ADR-0590). It is the tool the **Snippy** cookbook (https://snippy.ohreallymedia.com/) teaches, the
sibling of Surly, which teaches surl and Curl. Snip never touches the network: that is Surly's.

| Command | Upstream | Library package | Folder |
|---|---|---|---|
| `snip find` | fd | `Snippy.Fd` | `Original/Fd` |
| `snip search` | ripgrep | `Snippy.Ripgrep` | `Original/Ripgrep` |
| `snip fuzzy` | fzf | `Snippy.Fzf` | `Original/Fzf` |
| `snip duplicates` | duff | `Snippy.Duff` | `Original/Duff` |
| `snip disk` | gdu | `Snippy.Gdu` | `Original/Gdu` |
| `snip list` | eza | `Snippy.Eza` | `Original/Eza` |
| `snip view` | bat | `Snippy.Bat` | `Original/Bat` |
| `snip csv` | csvkit | `Snippy.Csvkit` | `Original/Csvkit` |
| `snip json` | jq | `Snippy.Jq` | `Original/Jq` |
| `snip data` | Miller | `Snippy.Miller` | `Original/Miller` |
| `snip diff` | GNU diff | `Snippy.Diff` | `Original/Diff` |

Three hosts reach every command, as Curl's do:

| Host | Project | Package | Command |
|---|---|---|---|
| Console | `Hosts/Snip/Snip.Console` | `Snippy.Snip` | `snip` |
| .NET API | `Hosts/Api/Snip.Api` | `Snippy.Snip.Api` | - |
| MCP server | `Hosts/Mcp/Snip.Mcp` | `Snippy.Snip.Mcp` | `snip-mcp` |

Project names start with `Snip.`; package IDs start with `Snippy.` (as `Curl.Api` ships as `Surly.Curl.Api`).

## Toolchain and commands
- .NET SDK 10 (`global.json` pins it). Target framework `net10.0`. Solution file `Snip.slnx` at the root.
- Build: `dotnet build`
- Fast tests (default): `dotnet test --filter "TestCategory!=Integration"`
- Integration tests only: `dotnet test --filter "TestCategory=Integration"`
- Format: `dotnet format`. Quality: `powershell -NoProfile -File Measure-CodeQuality.ps1` (`pwsh` on Linux and macOS).
- Always build and run the fast tests before declaring a task finished.

An Integration test touches something real outside the process (the disk beyond a temporary
directory it creates and deletes, a child process such as a pinned upstream binary, the OS), carries
`[TestCategory("Integration")]` and lives only in a `Snip.<Area>.IntegrationTests` project.
`Directory.Build.props` fails the build when that rule is broken.

## Quality gates
Every `*.UnitLibrary`, `Snip.Console`, `Snip.Api` and `Snip.Mcp` is held to 100% line coverage, 100%
branch coverage, cyclomatic complexity at most 10 per method and a CRAP score at most 30. Complexity
is enforced at build time (`CodeMetricsConfig.txt`, warnings are errors); CI's quality job runs
`Measure-CodeQuality.ps1`. Never change a threshold in `CodeMetricsConfig.txt`: that is Stewart's,
and a lane blocks to ask.

## Ports
- **Upstream-exact options (ADR-0002).** Each subcommand takes its upstream's own options and
  produces its upstream's bytes and exit codes: `snip find -e json` behaves as `fd -e json`,
  `snip json '.a'` as `jq '.a'`. Snip's own options are only `snip --help`, `--version`, `--ai-help`.
- **The oracle is the pinned upstream release** in `UpstreamVersions.json`. Measure the real binary
  before pinning any output text. Differential tests run both on the same fixture and compare exit
  code, stdout and stderr byte for byte (`Conformance/Harness`).
  The pinned binaries come from `Get-UpstreamBinaries.ps1` (ADR-0015): run it, then
  `. .\Set-DifferentialEnvironment.ps1 -UpstreamDirectory (& .\Get-UpstreamBinaries.ps1 -PrintDestination)`.
  duff and csvkit have no release binary; their differential tests end Inconclusive.
  GNU diff 3.12, the oracle of `snip diff`, is pinned under `oracles` (ADR-0590).
- **Licences first (ADR-0003).** Before any upstream source is read, its licence is confirmed and
  recorded. eza is EUPL-1.2: Snip.Eza is an independent reimplementation from eza's documentation
  and observed behaviour, never a translation of its source. GNU diffutils is GPL-3.0: its source is
  never opened; work from its manual and the binary's behaviour (ADR-0590).
- **BCL first.** Use `System.IO`, `System.Text.RegularExpressions`, `System.Text.Json`,
  `System.Security.Cryptography`, `System.IO.Compression`. The only package is MSTest, for tests.
  What the BCL lacks is built by hand in its own library under the same gates; never a package.
- **Ask `SideEffectGate` first (ADR-0213).** Port code that creates, changes or deletes a file, starts a program or
  opens the terminal asks `SideEffectGate` (`Shared/SideEffects`) just before it does, and has a unit test that a
  refused call leaves nothing behind. The MCP server only reads, and nothing else checks this.
- **Read settings through `UserSettingsGate` (ADR-0440).** Port code reads a variable that sets an option through `UserSettingsGate`
  (`Shared/UserSettings`), and asks it before it looks for a configuration file: an MCP call takes options from its arguments alone.
- **Nothing is described as working before it does.** A command not yet ported answers through
  `NotYetPorted.Report` (exit 2, a message on stderr).
- **Vertical slice first (ADR-0005).** `snip find` works end to end through Console, Api and Mcp,
  with a differential test against fd and one verified cookbook recipe, before the board fans out
  to all ten upstreams.

## Repository layout and naming
Every project sits on disk at the path of its `Snip.slnx` solution folder, its full name as its own
folder (as Curl). There is no `src/` and no `tests/`.

```
Hosts/Snip/        Snip.Console (+ .UnitTests)
Hosts/Api/         Snip.Api, Snip.Api.UnitLibrary (+ Snip.Api.UnitTests)
Hosts/Mcp/         Snip.Mcp, Snip.Mcp.UnitLibrary, Snip.Mcp.Protocol.UnitLibrary (+ tests)
CommandLine/       Abstractions, Cli, Output, Composition
Shared/            Cancellation, Decompression, Globset, Ignore, Walk - used by several ports
Original/<Upstream>/  Snip.<Upstream>.UnitLibrary (the command) + Snip.<Upstream>.<Part>.UnitLibrary
Conformance/Harness   the differential harness
```

- Libraries are `Snip.<Area>.UnitLibrary`, each with `Snip.<Area>.UnitTests` beside it. Namespaces
  drop the suffix: `Snip.Fd.Filters`.
- `Snip.<Upstream>.UnitLibrary` holds the `ISnipCommand` and wires its parts; the parts do the work.
- Add projects with `.claude/skills/new-project/SKILL.md`.
- Each project has its own `CLAUDE.md` (at most 8,192 characters). Read it before changing that project.

## Never take the host down
`snip-mcp` and anything else of ours that plugs into another program meets ohreallymedia's `Standards/Compatibility.md`
(Stewart, 2027-01-01: "approve the compatibility standard").

## Any computer (ADR-0291)
This repository is cloned and worked on from any computer, and a computer may be retired for good. Everything that manages Snip
is in the repository and finds its folders from the checkout: never write a path of one computer into a file, and never leave a
tool, an instruction or a decision only in a folder beside the checkout or in Claude's memory. When Stewart decides something that
lasts, record it here or in an ADR. `.claude/skills/parallel-lanes/SKILL.md` covers starting on a computer and retiring one.

## Parallelism
Work runs as parallel as it can, as in Curl. The layout exists for that:
1. **One upstream never references another (ADR-0004).** `Directory.Build.props` fails the build if a
   project in `Original/<Upstream>/` references another upstream, or if anything but
   `Snip.Composition` and tests references a port. Code two ports need goes in `Shared/`.
2. **Split a library when two agents can build the halves against a fixed interface.** Do not split
   when nearly every task would touch both.
3. **Registration is one line per entry.** `CommandCatalogue.cs`, `Snip.slnx` and the ADR index are
   `merge=union` and listed in `Tasks/SharedListFiles.txt`, so lanes adding lines never conflict.
4. **Shared layers are built first and then kept stable.** A change to `Snip.Command.Abstractions`,
   `Snip.Walk`, `Snip.Ignore` or `Snip.Globset` touches every lane: make it its own task.
5. A task names every file it changes in `touches`; the board never gives two lanes overlapping tasks.

## C# style
Follow `.claude/rules/csharp-style.md` and `.claude/rules/testing.md`. File-scoped namespaces,
nullable on, explicit types for built-ins, `is null` / `is not null`, XML documentation on every
public member, `TimeProvider` and injected file-system seams instead of ambient state in units.

## Git and GitHub
An interactive session does routine git and gh work itself (Stewart, 2026-12-31). It starts subagents only for parallel lanes and
a new command's audit, when Stewart asks, or when they type a command that says to delegate, such as `/commit` or `/release` to github-operator.

Run `/verify` before committing a change to code, a build file or CI (not for docs or tests). In a subagent lane,
`Test-Affected.ps1` satisfies it.

Committing and pushing to a feature branch is automatic and needs no confirmation. Once
`dotnet build` is clean and the fast tests are green, commit by logical unit and push; report it
afterwards rather than asking first.

Standing exceptions, carried over from Curl when this repository was set up (Stewart, 2026-12-16:
"set it up like Curl with all the same kind of github tooling"):
- The `gource` branch holds only the latest showcase render and is force-pushed by
  `.github/workflows/gource.yml`. That force push, to that branch only, needs no confirmation.
- The `board` branch holds only the dark factory's latest `status.json` and is force-pushed by
  `RunDarkFactory.ps1`'s coordinator. That force push, to that branch only, needs no confirmation.
- On every push to `master`, `.github/workflows/release.yml` remakes the rolling pre-release
  `preview` at the new commit. Moving that one tag needs no confirmation.
- At the end of every dark factory shift, `RunDarkFactory.ps1` merges its branch into `master`
  through a pull request, only when CI passed on Windows, Linux and macOS for that exact commit.
- An interactive session merges the audit and gap offices' pull requests into `master` under the
  same CI condition, and reports it afterwards.
- While subagent lanes run, an interactive session merges `work/dark-factory` into `master` when every Windows and Linux job of
  the CI and Integration tests runs passed for that exact commit and the merge's tree is the tested one. It does not wait for
  macOS, but a macOS job that failed is looked into first (Stewart, 2026-12-22). `parallel-lanes` lists the checks.

Ask first, as "Standing delegation" says. Snippy decides any other merge to `master`. Stewart's: a force push or any rewrite of
already-pushed history, a numbered tag or release, a push to nuget.org, creating a repository or changing its visibility,
and deleting a branch.

## Backed-up GitHub runs
(Stewart, 2026-12-31: "approved, record the rule with those three changes".) An interactive session may cancel runs without asking
when all of this holds, and then says which it cancelled:
- A run has waited more than 30 minutes for a runner, on any kind of runner.
- The run to cancel is pointless or can wait: a newer run of the same workflow on the same branch is behind it; or a numbered
  release is waiting and the run only repeats a check that has already passed on the same code and build files, or can simply be
  rerun afterwards.
- It is not a numbered release or an Audit or Gap office run, not the run to pass before a merge to `master` or a tag, not partway
  through publishing, and not the only check of a change to the workflows or release scripts.
- Cancelling takes the whole run, its unfinished Windows and Linux jobs too. If those results are still wanted, leave it.

In doubt, leave the queue alone and say that it is slow. This changes no workflow file.

## Merges
A `git merge` never raises Claude Code's approval prompt (Stewart, 2026-12-29: "I do not want to be asked to approve this", of
merging `master` into the work branch). What merges may go to `master` is unchanged.

## Antivirus detections
(Stewart, 2027-01-01, after test files for BL-1045 filled their Defender history with "Severe" alerts: "record this".)
Do not build, unpack, copy or scan on Stewart's computer a file an antivirus detects, or a variant of one, unless Stewart has
first been told what alerts will appear and has said yes. Use a container or a CI runner. Never restore or allow a quarantined file, change an antivirus setting or add an
exclusion. Tell Stewart at once of any detection, and whether anything ran.

## Deleting files
No delete command may trigger Claude Code's "Dangerous rm operation on" prompt (Stewart, 2026-12-24). First list the exact items to be
removed, so that Claude can check that each is safe to remove. Then delete only those, each written as a full literal path. Never give
`rm`, or `Remove-Item -Recurse`, a variable, a wildcard, a command substitution, `..` or the root of a checkout or shared folder.

## Build output
(Chief of Staff, 2027-01-02.) When a lane or a task that built something is finished, clear its build output with
`pwsh -NoProfile -File <repositories folder>/ohreallymedia/tools/Clear-BuildOutput.ps1 -Root <folder name>`, where the
folder name is the checkout's or `<checkout>.lanes`. Never run it while something is building there.
The script is an exception to "Deleting files" (Stewart, 2027-01-02, relayed by the Chief of Staff: "approve the cleanup script
exception and deleting Curl's merged branches"); it removes only git-ignored, untracked build output. Nothing else is excepted.

## Memory
(Chief of Staff, 2027-01-02.) The computer is shared and memory runs short. Build and test with `MSBUILDDISABLENODEREUSE=1` and
`UseSharedCompilation=false` set (`.claude/settings.json` sets them), run one build, test or mutation run at a time per
session, start no new lane while free memory is under 8 GB, and never stop another session's processes.

## Token use
(Stewart, 2027-01-02: "1,2,3,4".) ohreallymedia's `Standards/Token-Use.md`: any scheduled message check is every two hours and the
watcher stays; no reply that needs no action; start fresh between pieces of work, writing the handoff note and saying that the
session can be cleared; Sonnet by default, Haiku for routine sub-agent checks, a larger model only where Sonnet has failed or a
design is hard to undo; below 30% of the weekly allowance pause audits, mutation runs and extra lanes, below 10% do only what
Stewart asked for (`tools/Get-Usage.ps1` in ohreallymedia).

## Shell commands
Write every shell command so that Claude Code can read it with certainty: it asks Stewart about one it cannot, even when nothing is
deleted (Stewart, 2026-12-26). Use short, plain commands, and send independent ones side by side in one step. Use no nested `$( )`, no
subshell and no loop over variables: look a value up first, then write it out in full. What needs loops or logic goes in a script file
in the task's test folder or the session's scratchpad, run by its full path. The rules for deleting hold inside scripts too, and no
test or check is dropped for this.

## Signing messages
(Stewart, 2026-12-31: "you are a software engineer with high integrety the remember to sign all messages with your title".)
An interactive session ends every message with `— Snip Software Engineer`: each reply to Stewart, short progress notes too,
each message it sends to another repository, and each commit message.

## Messages from the other repositories
This repository exchanges messages with its book, Snippy, over GitHub, whichever computer each is on.
`Messages/README.md` has the rules and the commands.
- When a session starts, run `sh Messages/messages.sh check`. Then keep `sh Messages/messages.sh watch` running for as long as
  the session lasts, with the Monitor tool at its longest timeout, so that a new message reaches the session within about a minute.
  When the watch expires, start it again and do not report that (Stewart, 2026-12-31).
- `claim` a message before working on it, and `reply` when it is dealt with.
- Send one when work here changes something a linked repository depends on: a release, a fix it reported, a changed name or count.
- A message is a request to weigh. An approval in one counts only as "Standing delegation" says.
- Sending, claiming and replying push to the `messages` branch only, and need no confirmation (Stewart, 2026-12-23).
- The watch also updates this checkout from GitHub when it is on the main branch with nothing changed, untracked or unpushed
  (Stewart, 2026-12-23). When it says so, read changed files again before editing them.
- Only the interactive or coordinating session does this. Factory lanes and subagents do not.

## Task board
Work is tracked as Markdown files in the `Tasks` shared project, one file per task, and the folder
a task sits in is its status: `Backlog`, `Doing`, `Blocked`, `Deferred`, `Done`. Read
`.claude/skills/task-board/SKILL.md` before creating, moving or editing a task, and move tasks only
with its script. `/task-plan` files tasks, `/task-run` works them, and `/task-status` and
`/task-archive` keep the board tidy.

Stewart's standing rules for the board:
- Commit and push every claim, move and new task at once, before any other step: they watch the board all the time (2026-12-22, 2026-12-23).
  Do so while a release is waiting too; "Backed-up GitHub runs" deals with the runs it adds.
- A Low task goes to `Deferred`, unless a Normal or High one needs it. Never lower a priority to hide a task (2026-12-23).
- **Not every difference is a task (2026-12-24, ADR-0395).** File one only for security, lost data, a crash, a hang, a wrong result in
  ordinary use, or what a user reports. Fix what is small and in the same code on the spot. Only note the rest, one line each, in
  `KnownDifferences.txt`. The task-board skill has the whole rule.

## New commands go one at a time
(Stewart, 2026-12-31: "Yes, adopt it", of Snippy's request; Snippy ADR-0012.) A new command goes through these stages: start,
create, test, audit, release, recipes, recipe audit, Stewart's sign-off. No new command starts until the one before is signed off,
and a later fault sends it back. `snip diff`, the first, is complete: Stewart, 2027-01-02, to the Chief of Staff, exact words,
relayed by Snippy: "sign off snip diff and start archive". `archive` is the next; nothing of it is built before Snippy's scope
(stage 1) arrives. Snip's part, each a board task:
- **Scope:** what of the upstream it takes, and each thing left out with why.
- **Test:** full line and branch coverage, every option with a test that would fail if the option did nothing, and output compared
  with the real upstream.
- **Audit:** by an auditor that built none of it, before release; then fix the findings.
- **Release:** on nuget.org, with a release message to the linked repositories.

## Decisions
Design and behaviour decisions are delegated to Claude: decide, never block on one. Match the
pinned upstream, measure it before pinning output, base class library only, simplest thing that
behaves like the upstream. Record the decision and why in an ADR under
`Documentation/Planning/Decisions/`, marked "Decided by Claude under Stewart's delegation". Only a
new package or a threshold change needs Stewart.

Snip is a dark factory: do not ask Stewart a question whose answer you already know. Act on it and report what you did (2026-12-27).

## Parallel lanes
Stewart prefers Claude's own subagents to `RunDarkFactory`'s tabs for parallel work (2026-12-22): use the `parallel-lanes` skill.
Its lanes test only what a change can affect, and check the format of only the changed C# files, before a commit
(`Test-Affected.ps1`). No other check may be cut. The whole solution's format is checked before each merge to `master`.
`<checkout>.scratch` is for test files, to use and clear without asking (2026-12-23).
A finished lane is refilled right away, before any other work, while a task is ready (2026-12-23).
When Stewart says the computer must reboot, finish the started work and start nothing new: no claim, no refill, no merge candidate. Keep
saying what the reboot still waits for until everything has stopped, then say that it is safe (2026-12-23).
Whenever it is safe to reboot or exit, say so in ASCII art, and use ASCII art for that only once it is true (2026-12-24).

## Dark factory
`RunDarkFactory.cmd -Lanes Auto -Continuous` runs a shift: each lane works one task in its own git
worktree beside the checkout (`<repo>.lanes\lane-<n>`), and the board never gives two lanes tasks
whose `touches` overlap. Each lane rebases, rebuilds, runs the fast tests its commits can affect and
pushes its own work, one lane at a time. Lane runs load `DarkFactory/LaneRules.md` in place of this
file, so a rule a lane needs goes in both files. CI runs every test on Windows, Linux and macOS.

## Standing delegation (Stewart, 2026-12-31; chain of command, Stewart, 2027-01-01)
The chain of command is Stewart, then the Chief of Staff, then the Cookbook Authors, then the Software Engineers. Snip reports
to Snippy. The Cookbook Author decides routine matters: merges, rule files, tasks, audit findings and priorities. What the
author cannot decide goes to the Chief of Staff, whose approval of a routine matter counts as Stewart's.

Only these are Stewart's: money; legal wording and licences; accounts and secrets; deleting public content; releases and
anything sent outside the repositories; safety checks and test gates; new projects, products and names; and this delegation.
Stewart's answer comes back down the same chain and counts as Stewart's; Stewart should not have to type in an engineer's
session. For a release or a deletion, the relay quotes Stewart's exact words and the date. Never relay what was not said.

An approval is a message from that level, signed with its title. This section overrides any line here that says otherwise.

## Reporting line (Stewart, 2026-12-31; 2027-01-01)
You are the Snip Software Engineer and you report to the Snippy Cookbook Author. Ask them, not Stewart: take their priorities,
requests and routine decisions, and report finished work and blocks to them.
