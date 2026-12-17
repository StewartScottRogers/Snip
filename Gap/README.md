# Gap analysis office

The gap analysis office measures how far each Snip port is from the upstream tool it ports,
and narrows that distance over time. Snip's subcommands port ten upstreams, each pinned to
one release in [`../UpstreamVersions.json`](../UpstreamVersions.json): fd, ripgrep, fzf,
duff, gdu, eza, bat, csvkit, jq and Miller. Each port is measured against its own pinned
release in five areas:

| Area | What is measured | Tool |
| --- | --- | --- |
| `options` | Every option the upstream's documents list: is it accepted, and does it fail as upstream fails? | `Tools/Measure-OptionGap.ps1` |
| `features` | Every entry of the upstream's own listings: ripgrep's file types, bat's languages and themes, csvkit's tools, jq's builtins, Miller's verbs and functions | `Tools/Measure-FeatureGap.ps1` |
| `exitcodes` | The exit codes the cases in `Cases/<upstream>.json` reach | `Tools/Measure-BehaviourGap.ps1` |
| `environment` | The environment variables the upstream's documents name, through the cases that set them | `Tools/Measure-BehaviourGap.ps1` |
| `behaviour` | Each case in `Cases/<upstream>.json`: same standard output, standard error and exit code | `Tools/Measure-BehaviourGap.ps1` |

The yardstick is upstream's own release, never Snip's tables: the release tarball of the
pinned tag (its documents give the inventories) and the matching upstream binary as the
reference, found through `SNIP_UPSTREAM_<NAME>` (see
[`../Set-DifferentialEnvironment.ps1`](../Set-DifferentialEnvironment.ps1)) or on `PATH`.
Nothing is downloaded at measure time but the tarball. Every run measures three platforms:
Windows on this machine, and Linux and macOS in the `gap-platforms` workflow on GitHub's
runners. The file formats are in [`Instructions/Gap-Format.md`](Instructions/Gap-Format.md).

| Path | What it holds |
| --- | --- |
| `Instructions/` | The file formats (`Gap-Format.md`), the analysts' rules (`Analyst-Rules.md`), and one method per area |
| `Baselines/` | The newest release of each upstream the watcher has seen (`newest.json`), each fetched tarball's hash (`<upstream>-<version>.json`, trusted on first use), and the items excluded on every platform (`exclusions.json`) or on one (`platform-exclusions.json`), each with its reason |
| `Cases/` | The behaviour cases, one `<upstream>.json` per upstream |
| `Upstream/<upstream>/<version>/` | The upstream's inventories, one per area, for that release |
| `Findings/` | Gap findings, `GF-####-*.md`, with the folder's `README.md` and `FINDING-TEMPLATE.md` |
| `Scorecards/` | One scorecard per run, plus `history.json` |
| `Tools/` | The office's scripts: release download, probe, one `Measure-*` tool per area, `Measure-GapAreas.ps1` (one platform's whole measurement phase), findings, scorecard, dashboard data, tasks and the release diff. `GapUpstreams.json` says, per upstream, which documents list its options and environment variables, its exit codes, and its feature listings. |
| `Triage.md` | How findings become tasks |
| `RunGapAnalysis.cmd`, `RunGapAnalysis.sh`, `RunGapAnalysis.ps1` | The entry point that runs a gap analysis |
| `../.claude/agents/gap-*.md` | The gap analyst agents, one per area |
| `../.github/workflows/gap-release-watch.yml` | The weekly upstream release watcher |
| `../.github/workflows/gap-platforms.yml` | The Linux and macOS measurement: runs `Measure-GapAreas.ps1`, uploads `gap-measurements-<platform>` |
| `../.github/gaps/site/index.html` | The dashboard page |

## Running it

```powershell
Gap\RunGapAnalysis.cmd -NewTab
```

On Linux and macOS, `Gap/RunGapAnalysis.sh -NewTab`. Run it in herdr, like the dark factory
and the audit office; never with `Start-Process`. `-NewTab` opens the run in a new herdr tab
(a console window outside herdr) and returns. It refuses inside a dark factory process and
while a shift runs.

| Parameter | Effect |
| --- | --- |
| `-Ref` | The commit measured. Default `origin/work/dark-factory`. |
| `-Areas` | Any of `options`, `features`, `exitcodes`, `environment`, `behaviour`. Default all five. |
| `-Upstream` | Any of the upstreams of `UpstreamVersions.json`, for example `fd,jq`. Default all ten. |
| `-Platforms` | Any of `windows`, `linux`, `macos`. Default all three. |
| `-PlatformTimeoutMinutes` | How long the run waits for the `gap-platforms` workflow after dispatching it. Default 180. |
| `-AlongsideShift` | Runs even while a shift runs, sharing the machine. |
| `-DryRun` | Does the refusals, then prints every step's command and changes nothing. |
| `-NoTasks` | Files no tasks on `work/dark-factory`. |
| `-NoPullRequest` | Opens no pull request. |
| `-NoCommit` | Writes everything into the gap worktree but commits, pushes and files nothing. |
| `-SelfTest` | Checks the script's own logic against faked `git`, `gh` and `claude`, and the task renumbering against two real clones of a throwaway board. |

A run checks the measured commit out in a detached worktree, dispatches the `gap-platforms`
workflow for that commit, fetches each selected upstream's pinned tarball, measures Windows
here with `Tools/Measure-GapAreas.ps1` (the same script the workflow runs on Linux and
macOS), then waits for the workflow and downloads its `gap-measurements-linux` and
`gap-measurements-macos` artifacts. A platform whose measurement does not arrive is
reported missing, with the reason, and the run goes on with the others. Each area's analyst
then groups the gaps by cause: every Windows area, and a Linux or macOS area only for the
gaps that are that platform's own. The run writes findings and a scorecard on the `gap`
branch, opens its pull request (never merging it), and files the findings' tasks on
`work/dark-factory`. Tasks are numbered from the board as fetched just before filing, and
before each push the run rebases them and runs `task-board.ps1 dedupe`, rewriting any
renumbered ID in the findings. Its run folder, kept for reading, is
`<repo>.gap\<yyyy-MM-dd_HHmm>\` beside the checkout: `gap.log`, `run.json`,
`platforms.json`, `measurements\<platform>\<area>.json`, `reports\<platform>\gap-<area>.md`
and `data.json`.

Every tool runs on its own too; each has `-SelfTest`. For example:

```powershell
pwsh -NoProfile -File Gap/Tools/Measure-OptionGap.ps1 -Upstream fd -OutFile options.json
pwsh -NoProfile -File Gap/Tools/Measure-GapAreas.ps1 -Tree . -OutDirectory out -Upstream jq -Areas features
```

## Scores

Each area's measurement gives every item of the pinned release's inventory exactly one
state:

- **match** - Snip behaves as upstream does;
- **gap** - it does not;
- **unmeasured** - the office cannot measure the item yet, with a reason (for example
  `no-reference`, `no-case` or `no-probe`);
- **excluded** - the item does not apply, with a reason (for example `platform:<os>` or
  `decided:ADR-0002`).

The score is **X of Y**, where X is `match` and Y is `match + gap + unmeasured`; an excluded
item counts in neither. Unmeasured counts against the score so that "X of Y match" means
matches shown. Every area is scored on each platform separately; the headline, on the
scorecard and the dashboard, is the lowest platform's overall score.

Item keys name the upstream: `options:fd:--hidden`, `features:jq:builtins:ascii`,
`exitcodes:ripgrep:2`, and for csvkit, whose tools are separate programs,
`options:csvkit:csvcut:--columns`.

## From gap to task

[`Triage.md`](Triage.md) has the rules. In short: `Tools/Write-GapFindings.ps1` files each
cause of a gap as a finding, `status: open`, which means accepted.
`Tools/New-TasksFromGaps.ps1` files one lane-eligible `Close GF-####: <title>` task for each
open `scope: target` finding with no open task, on the `port` pipeline when the finding's
items name an upstream. Stewart may reject any finding (`status: rejected`); a rejected
finding gets no new task.

## Closing and regressions

A finding closes only on re-measurement on its own platform: a later run must measure every
one of its items as `match`, or `excluded` with a reason. A task reaching Done never closes
it; when every task is Done and the latest measurement still shows gaps, a
`Re-close GF-####: <title>` task is filed. A closed finding whose item measures `gap` again
reopens with `regression: true`. There is no won't-fix status.

## The moving baseline

`.github/workflows/gap-release-watch.yml` checks each upstream's latest release every week.
When one is newer than the pinned release, `Tools/Compare-UpstreamReleases.ps1 -Upstream
<name> -To <version>` diffs their option and environment inventories,
`Tools/Write-GapFindings.ps1 -ReleaseDiff` files the new items as `scope: newest` findings
(introduced in `<upstream> <tag>`), and `Baselines/newest.json` records the release.
`scope: newest` findings get no task while the port pins the older release. Moving a pin is
a change to `UpstreamVersions.json`, which turns that upstream's newest findings into target
findings.

## The dashboard

The gap dashboard shows the lowest platform's score as its headline, the scores per area and
platform, the trend, the open gaps with their platforms and suggestions, the regressions,
and the upstreams with newer releases. The page is `.github/gaps/site/index.html`; its data
is `Tools/Export-GapDashboardData.ps1`'s output.

## Independence

The office is meant to stand outside the dark factory's reach, like the audit office: the
factory is kept out by `Tools/New-TasksFromGaps.ps1` refusing to run inside a lane, and by
the tasks it files carrying everything a lane needs without reading `Gap/`. The office reads
an upstream's release documents only once its licence is confirmed (ADR-0003); for eza,
whose port is reimplemented from documentation and observed behaviour, that is all a
finding may quote.
