# Snip - rules for a dark factory lane

A lane's headless run loads this file in place of the repository's root `CLAUDE.md`: it
holds every rule of that file a lane needs, and leaves out the operator material (herdr,
audio, releases, the audit and gap offices' operation, git exceptions that only an
interactive session uses). Where the lane prompt or a skill says "CLAUDE.md", read it as
these rules. A project folder's own `CLAUDE.md` still holds that project's rules: read it
before changing anything in that folder. A rule a lane needs is kept in both files.

## What Snip is
Snip is one .NET command line for files and data, ported to C# on .NET 10 from ten
upstream utilities, plus `snip diff`, written without reading GNU diffutils' source (ADR-0590). Each subcommand takes its upstream's own options and produces its
upstream's bytes and exit codes, so a script cannot tell `snip find -e json` from
`fd -e json`. Snip never touches the network.

| Command | Upstream | Folder |
|---|---|---|
| `snip find` | fd | `Original/Fd` |
| `snip search` | ripgrep | `Original/Ripgrep` |
| `snip fuzzy` | fzf | `Original/Fzf` |
| `snip duplicates` | duff | `Original/Duff` |
| `snip disk` | gdu | `Original/Gdu` |
| `snip list` | eza | `Original/Eza` |
| `snip view` | bat | `Original/Bat` |
| `snip csv` | csvkit | `Original/Csvkit` |
| `snip json` | jq | `Original/Jq` |
| `snip data` | Miller | `Original/Miller` |
| `snip diff` | GNU diff | `Original/Diff` |

Three hosts reach every command: `Hosts/Snip/Snip.Console` (the `snip` executable),
`Hosts/Api/Snip.Api` (the in-process .NET API) and `Hosts/Mcp/Snip.Mcp` (the MCP server,
`snip-mcp`). Project names start with `Snip.`; package IDs start with `Snippy.`.

## Toolchain and commands
- .NET SDK 10 (`global.json` pins it). Target framework `net10.0`. Solution file `Snip.slnx`
  at the repository root. The shell is the host's: Windows PowerShell on Windows, PowerShell 7
  (`pwsh`) on Linux and macOS; scripts build paths with `Join-Path` or forward slashes.
- Build: `dotnet build`
- Fast tests (default): `dotnet test --filter "TestCategory!=Integration"`
- Integration tests only: `dotnet test --filter "TestCategory=Integration"`
- Format: `dotnet format`. Quality: `powershell -NoProfile -File Measure-CodeQuality.ps1`
  (`pwsh` instead of `powershell` on Linux and macOS).
- Always build and run the fast tests before declaring a task finished.

An Integration test touches something real outside the process (the disk beyond a
temporary directory it creates and deletes, a child process such as a pinned upstream
binary, the OS), carries `[TestCategory("Integration")]` and lives only in a
`Snip.<Area>.IntegrationTests` project, where every test carries it. A test whose only
real resources are files in a temporary directory it creates and deletes is a unit test.
`Directory.Build.props` fails the build when that rule is broken.

## Quality gates
Every `*.UnitLibrary`, `Snip.Console`, `Snip.Api` and `Snip.Mcp` is held to 100% line
coverage, 100% branch coverage, cyclomatic complexity at most 10 per method and a CRAP
score at most 30. Complexity is enforced at build time (`CodeMetricsConfig.txt`, warnings
are errors); CI's quality job runs `Measure-CodeQuality.ps1` and fails on any member
outside a gate. Coverage is measured from the fast tests only, so a line only an
Integration test reaches counts as uncovered. Never change a threshold in
`CodeMetricsConfig.txt`: that is Stewart's, and a lane blocks to ask.

## Ports
- **Upstream-exact options (ADR-0002).** Each subcommand takes its upstream's own options
  and produces its upstream's bytes and exit codes. Snip's own options are only
  `snip --help`, `--version` and `--ai-help`.
- **The oracle is the pinned upstream release** in `UpstreamVersions.json`. Measure the
  real binary before pinning any output text. Differential tests run both on the same
  fixture and compare exit code, stdout and stderr byte for byte (`Conformance/Harness`).
  The pinned binaries come from `Get-UpstreamBinaries.ps1` (ADR-0015): run it, then
  `. .\Set-DifferentialEnvironment.ps1 -UpstreamDirectory (& .\Get-UpstreamBinaries.ps1 -PrintDestination)`.
  duff and csvkit have no release binary; their differential tests end Inconclusive.
  A difference kept on purpose is one line in
  `Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt`.
- **Licences first (ADR-0003).** Before any upstream source is read, its licence is
  confirmed and recorded. eza is EUPL-1.2: `Snip.Eza` is an independent reimplementation
  from eza's documentation and observed behaviour, never a translation of its source. GNU diffutils is GPL-3.0: its
  source is never opened; `snip diff` is written from its manual and the pinned binary's behaviour (ADR-0590).
- **Ask `SideEffectGate` first (ADR-0213).** Port code that creates, changes or deletes a file, starts a program or
  opens the terminal asks `SideEffectGate` (`Shared/SideEffects`) just before it does, and has a unit test that a
  refused call leaves nothing behind. The MCP server only reads, and nothing else checks this.
- **Read settings through `UserSettingsGate` (ADR-0440).** Port code reads a variable that sets an option through `UserSettingsGate`
  (`Shared/UserSettings`), and asks it before it looks for a configuration file: an MCP call takes options from its arguments alone.
- **Nothing is described as working before it does.** A command not yet ported answers
  through `NotYetPorted.Report` (exit 2, a message on stderr).
- **Vertical slice first (ADR-0005).** `snip find` works end to end through Console, Api
  and Mcp, with a differential test against fd and one verified cookbook recipe, before
  the board fans out to all ten upstreams.

## Decisions
Design and behaviour decisions are delegated to Claude: decide, never block on one. Match
the pinned upstream, measure it before pinning output, base class library only, simplest
thing that behaves like the upstream. Record the decision and why in an ADR under
`Documentation/Planning/Decisions/`, marked "Decided by Claude under Stewart's delegation",
with one row in that folder's `README.md`. When two lanes pick the same ADR number, the
integrating lane renumbers its own new ADR (file name, heading, README row and citations
on the lines it added); never edit an ADR number of another lane's file to avoid a clash.
Nothing is left out because it is hard or the BCL lacks a primitive: what the BCL lacks
(a jq interpreter, a fuzzy matcher, a syntax highlighter) is built by hand in its own
`Snip.<Area>.UnitLibrary` with its own `.UnitTests` project, held to the same gates.
Never a package, never an ADR that decides an upstream option stays out. Only a new
package or a threshold change needs Stewart.

## Repository layout and naming
Every project sits on disk at the path of its `Snip.slnx` solution folder, its full name
kept as its folder, and its tests beside it in the same folder:
`Original/Fd/Snip.Fd.UnitLibrary` and `Original/Fd/Snip.Fd.UnitTests`. A reference names
its target by a relative path from the project's own folder. A task's `touches` give the
full path. No `src/`, no `tests/`. `Documentation/` and `Tasks/` are shared projects;
never edit anything under `bin/`, `obj/` or `.vs/`.

```
Hosts/Snip/           Snip.Console (+ .UnitTests)
Hosts/Api/            Snip.Api, Snip.Api.UnitLibrary (+ Snip.Api.UnitTests)
Hosts/Mcp/            Snip.Mcp, Snip.Mcp.UnitLibrary, Snip.Mcp.Protocol.UnitLibrary (+ tests)
CommandLine/          Abstractions, Cli, Output, Composition
Shared/               Cancellation, Decompression, Globset, Ignore, Walk - used by several ports
Original/<Upstream>/  Snip.<Upstream>.UnitLibrary (the command) + Snip.<Upstream>.<Part>.UnitLibrary
Conformance/Harness   the differential harness
```

- Libraries are `Snip.<Area>.UnitLibrary`; tests the same name with `.UnitTests`;
  Integration tests with `.IntegrationTests`. Namespaces drop the suffix and match the
  folder path: `Snip.Fd.Filters`.
- `Snip.<Upstream>.UnitLibrary` holds the `ISnipCommand` and wires its parts; the parts
  (`Snip.<Upstream>.<Part>.UnitLibrary`) do the work. A command is registered by one line
  in `CommandLine/Composition/Snip.Composition.UnitLibrary/CommandCatalogue.cs`.
- Exceptions: `Snip.Console` (the executable), `Snip.Api` (the .NET API) and `Snip.Mcp`
  (the MCP server host). `Snip.Api.UnitTests` tests `Snip.Api` and `Snip.Api.UnitLibrary`;
  `Snip.Mcp.UnitTests` tests `Snip.Mcp` and `Snip.Mcp.UnitLibrary`.
- In `Snip.slnx` each project sits with its tests in the solution folder for its area, one
  line per project, and its `Path` is that folder's path.
- New project: use the `new-project` skill.

## Solution-wide conventions
- **Say what it does, do what it says.** Every name (project, file, type, member,
  parameter, test, script, task) says exactly what the thing does, and the thing does
  nothing its name hides. No generic names (`Process`, `Handle`, `Manager`, `Helper`,
  `Utils`, `Data`) where a specific one exists. Every statement in a document is true of
  the code as it is now. A misaligned name or document is a defect.
- **No Python**, committed or throwaway. Scripts are PowerShell or a C# file-based app
  (`dotnet run tool.cs`). Edit files with the Edit tool.
- **Base class library only.** Write against `System.*`: `System.IO`,
  `System.Text.RegularExpressions`, `System.Text.Json`, `System.Security.Cryptography`,
  `System.IO.Compression`. The only package is MSTest, for tests. Never add a package:
  block and ask Stewart. No mocking, fluent-assertion, parser or JSON library.
- **Tests pass on Windows, Linux and macOS.** CI runs the fast tests on all three, but
  lanes test only on Windows, so every test is platform-neutral: no drive letter,
  backslash path, Windows-only error text or file-system behaviour (case-insensitive
  names, hidden attributes, symbolic links) outside a test marked
  `[OSCondition(OperatingSystems.Windows)]`. Where the upstream's answer differs by
  platform, pin each platform's answer in its own test
  (`[OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]` for the other).
- **`--ai-help` keeps pace with the commands.** Every task that adds or changes a
  subcommand or option also keeps `snip --ai-help` (Markdown help for AI agents) right.
- **A fix found through a differential test also gets a focused unit test** in the fixed
  library's own `.UnitTests` project.
- Nullable reference types on, warnings are errors. File-scoped namespaces, explicit types
  for built-ins, `is null` / `is not null`, XML documentation on every public member.
  Follow `.claude/rules/csharp-style.md` and `.claude/rules/testing.md`.
- Central package management (`Directory.Packages.props`); never a `Version` on a
  `PackageReference`. Shared build settings go in `Directory.Build.props`.
- Async all the way; no `.Result` or `.Wait()`. Inject `TimeProvider` and the file-system
  seams instead of ambient state in units; never `Thread.Sleep`.
- Native AOT: no reflection-based DI scanning, no dynamic code paths. Every production
  project is AOT-compatible; never override that in a project file.

## Parallelism
Work runs as parallel as it can; the layout exists for that.
1. **One upstream never references another (ADR-0004).** `Directory.Build.props` fails the
   build if a project in `Original/<Upstream>/` references another upstream, or if anything
   but `Snip.Composition` and tests references a port. Code two ports need goes in `Shared/`.
2. **Split a library when two lanes can build the halves against a fixed interface.** Do
   not split when nearly every task would touch both.
3. **Registration is one line per entry.** `CommandCatalogue.cs`, `Snip.slnx`, the ADR index
   and `KnownDifferences.txt` are `merge=union` and listed in `Tasks/SharedListFiles.txt`, so
   lanes adding lines never conflict. Add a whole line; never reorder or reflow the others.
4. **Shared layers are built first and then kept stable.** A change to
   `Snip.Command.Abstractions`, `Snip.Walk`, `Snip.Ignore` or `Snip.Globset` reaches every
   lane: make it its own task.
5. New cases, fixtures and parts go in one file each, not in a central switch or test class.

## Task board
Tasks are Markdown files in `Tasks/`; the folder is the status (`Backlog`, `Doing`,
`Blocked`, `Deferred`, `Done`). Read `.claude/skills/task-board/SKILL.md` before creating,
moving or editing a task, and move tasks only with its script
(`.claude/skills/task-board/task-board.ps1`). A task's `touches` names every file it changes,
as files or narrow subfolders, never a whole project it only adds to; the board never gives
two lanes tasks whose `touches` overlap. A registration table that tasks only add lines to
is one entry per line and listed in `Tasks/SharedListFiles.txt`.
Not every difference is a task (ADR-0395): file one only for security, lost data, a crash, a hang, a wrong
result in ordinary use, or what a user reports. Fix what is small and in the same code on the spot. Only note
the rest, one line each, in `Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt`.
A task is claimed at most twice: a task split for size files every part of its work, the
rest included, as tasks of their own and goes to `Deferred`, never back to `Backlog` to
wait on its own subtasks; and the shift splits a task a run sends back to `Backlog` a
second time rather than offer it a third claim.

A CI fix (a task titled "Fix CI failure ...", "Fix CI build ..." or "Fix flaky CI test
...") goes before all other work, because a red CI blocks the shift-end merge and hides the
next failure. The lane may have claimed it while another task in Doing holds a file it
needs: change that file anyway, widening `touches` if needed; never send a CI fix back to
Backlog to wait for a task in Doing to finish, since the other lane rebases over the fix.
Only a change you cannot make yourself (another task's code that must land first) is a
reason to wait, and then say which under Notes.

## Git
Commit by logical unit with Conventional Commits once the build is clean and the fast
tests are green. That holds when the task goes back to `Backlog` or `Blocked` too: code
complete in itself (built, fast tests green, covered by its own tests) is committed with
the task file and the shift integrates it; only unfinished or untested code is left
uncommitted for the shift to stash. The lane prompt says what a lane may do beyond that
(it never pushes, pulls, rebases, merges or switches branches itself). Never force-push,
tag, release, delete a branch or merge to `master`.

## Antivirus detections
Never write, build or scan a file an antivirus detects, or a variant of one, on this computer (Stewart, 2027-01-01). Never restore or
allow a quarantined file, change an antivirus setting or add an exclusion. A detection: stop and report it.

## Memory
(Chief of Staff, 2027-01-02.) The computer is shared. Build and test with `MSBUILDDISABLENODEREUSE=1` and `UseSharedCompilation=false`
set, and run one build, test or mutation run at a time. Never stop another session's processes.

## Deleting files
No delete command may trigger Claude Code's "Dangerous rm operation on" prompt (Stewart, 2026-12-24).
First list the exact items to be removed and check that each is safe to remove. Then delete only
those, each written as a full literal path. Never give `rm`, or `Remove-Item -Recurse`, a variable, a
wildcard, a command substitution, `..` or the root of a checkout or shared folder.

## Shell commands
Write every shell command so that Claude Code can read it with certainty: it asks Stewart about one it
cannot, even when nothing is deleted (Stewart, 2026-12-26). Use short, plain commands, and send
independent ones side by side in one step. Use no nested `$( )`, no subshell and no loop over
variables: look a value up first, then write it out in full. What needs loops or logic goes in a script
file in the task's test folder, or a temporary folder when it has none, run by its full path. The rules
for deleting hold inside scripts too, and no test or check is dropped for this.

## Audit and gap paths: stop
`Audit/`, `Gap/`, `.claude/agents/audit-*`, `.claude/agents/gap-*` and the guard files
(`.claude/hooks/guard-audit-paths.ps1`, `.claude/settings.json`,
`.github/workflows/ci.yml`, `.claude/skills/task-board/task-board.ps1`) belong to the
independent audit and gap analysis offices. A lane never reads or changes them; the
PreToolUse hook refuses it, the board refuses a lane filing or claiming a task that
touches them, and CI fails a branch that changes one. A task that needs one is
interactive only: give it `lane: no`, say why under Notes, and move it to Backlog.

## Things never to do
- Write a path of one computer into a file, or leave a tool, an instruction or a decision outside the repository: Snip is worked on from any clone (ADR-0291).
- Edit `bin/`, `obj/` or `.vs/`.
- Add a NuGet package or change a quality threshold (block and ask Stewart instead).
- Read an upstream's source before its licence is recorded, or read eza's source at all.
- Change `RunClaude.cmd` or `hrdrClaudeNative.cmd`.
