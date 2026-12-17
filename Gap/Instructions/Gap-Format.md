# Gap office file formats

This document defines, field by field, every file the gap analysis office's tools read and
write. `Gap/README.md` says what the office measures and why. Every gap tool builds against
the formats here. A tool that needs a field this document does not define changes this
document first.

## Rules for every file

- JSON is UTF-8 without a byte order mark. It parses with `ConvertFrom-Json` in Windows
  PowerShell 5.1 and in PowerShell 7. A hand-edited file may carry a `$comment` string
  field, which every reader ignores.
- Markdown and JSON use ASCII punctuation only, so PowerShell 5.1 reads them the same as
  PowerShell 7.
- Paths inside a file are repository-relative and use `/`.
- An **upstream** is a key of `UpstreamVersions.json`: `fd`, `ripgrep`, `fzf`, `duff`,
  `gdu`, `eza`, `bat`, `csvkit`, `jq` or `Miller`. A **version** is that upstream's git tag
  as `UpstreamVersions.json` pins it (`v10.5.2`, `16.0.0`, `jq-1.8.1`); its **number** is the
  dotted part (`10.5.2`, `1.8.1`). Where a file names one release of one upstream in text,
  it writes `<upstream> <version>`, such as `fd v10.5.2`; a list of them is joined with
  `, `.
- Dates are ISO 8601: a date is `yyyy-MM-dd`, a time is `yyyy-MM-ddTHH:mm:ssZ` in UTC.
- A **run stamp** is the local start time of a gap run, `yyyy-MM-dd_HHmm`. It names the run
  folder `<repo>.gap\<stamp>\` (written `<run>` below) and the run's scorecard.
- A field shown as `null` in a table may be JSON `null`. Every other field is always present.

The ten formats:

1. [Baselines](#1-baselines)
2. [Upstream inventory](#2-upstream-inventory)
3. [The item key rule](#3-the-item-key-rule)
4. [Area measurement](#4-area-measurement)
5. [Release diff](#5-release-diff)
6. [Analyst report block](#6-analyst-report-block)
7. [Gap finding](#7-gap-finding)
8. [Scorecard and history](#8-scorecard-and-history)
9. [Dashboard data](#9-dashboard-data)
10. [Against the newest version](#10-against-the-newest-version)

## 1. Baselines

### The pins, `UpstreamVersions.json`

At the repository root, outside the office: `{ "upstreams": { "<upstream>": { "repository",
"version", "command", "package", ... } } }`. It is the target: each port is measured against
its `version`. Moving a pin is a change to this file.

### Release manifest, `Gap/Baselines/<upstream>-<version>.json`

Written by `Get-UpstreamRelease.ps1` the first time it fetches a release (trust on first
use). Every later fetch of that release must produce the same `sha256`, or the tool stops.

| Field | Type | Meaning |
| --- | --- | --- |
| `upstream` | string | The upstream, `fd`. |
| `version` | string | The release's tag, `v10.5.2`. |
| `url` | string | The URL the tarball was downloaded from. |
| `sha256` | string | The tarball's SHA-256, 64 lowercase hexadecimal digits. |
| `fetched` | string | The date of the first fetch, `yyyy-MM-dd`. |

```json
{
  "upstream": "fd",
  "version": "v10.5.2",
  "url": "https://github.com/sharkdp/fd/archive/refs/tags/v10.5.2.tar.gz",
  "sha256": "0f1e2d3c4b5a69788796a5b4c3d2e1f00f1e2d3c4b5a69788796a5b4c3d2e1f0",
  "fetched": "2026-12-16"
}
```

### Newest, `Gap/Baselines/newest.json`

The latest release of each upstream the release watch has seen. Until the watch finds a
newer one, an upstream's entry is its pinned release.

| Field | Type | Meaning |
| --- | --- | --- |
| `upstreams` | object | One property per upstream. |
| `upstreams.<name>.version` | string | The newest release's version, as the watch read it. |
| `upstreams.<name>.tag` | string | Its git tag; readers prefer it to `version`. |
| `upstreams.<name>.published` | string | The date GitHub says it was published, `yyyy-MM-dd` (written by the watch). |
| `upstreams.<name>.checked` | string | The date of the last check, `yyyy-MM-dd` (written by the watch). |

Other fields (`repository`, `command`) are allowed and ignored.

```json
{
  "upstreams": {
    "fd": { "version": "10.6.0", "tag": "v10.6.0", "published": "2027-01-05", "checked": "2027-01-11" },
    "jq": { "version": "jq-1.8.1", "tag": "jq-1.8.1" }
  }
}
```

### Exclusions, `Gap/Baselines/exclusions.json` and `platform-exclusions.json`

`{ "items": [ { "key", "reason" } ] }` for items excluded on every platform, and
`{ "items": [ { "key", "platform", "reason" } ] }` for items excluded on one platform.
`Measure-GapAreas.ps1` records each listed item as `excluded` with its reason after the
area's tool runs. The reasons are in section 4.

## 2. Upstream inventory

`Gap/Upstream/<upstream>/<version>/<area>.json`, one file per area and release, built from
the release tarball (`Measure-OptionGap.ps1` for options, `Compare-UpstreamReleases.ps1`
for options and environment). It lists what upstream has. It holds no measurement.

| Field | Type | Meaning |
| --- | --- | --- |
| `area` | string | `options` or `environment`. |
| `upstream` | string | The upstream. |
| `version` | string | The release the inventory was read from. |
| `sources` | string[] | Present when written by `Measure-OptionGap.ps1`: the tarball files read, relative to its root; `{program}` stands for each csvkit tool. |
| `items` | object[] | One entry per upstream item, sorted by `key`. |
| `items[].key` | string | The item's key (section 3). |
| `items[].upstream` | string | The upstream. |
| `items[].program` | string | Options only: the program the option belongs to (`fd`, `csvcut`). |
| `items[].name` | string | The item as upstream writes it: `--hidden`, `-e`, `LS_COLORS`. |

```json
{
  "area": "options",
  "upstream": "fd",
  "version": "v10.5.2",
  "sources": ["doc/fd.1"],
  "items": [
    { "key": "options:fd:--hidden", "upstream": "fd", "program": "fd", "name": "--hidden" },
    { "key": "options:fd:-H", "upstream": "fd", "program": "fd", "name": "-H" }
  ]
}
```

The features area has no stored inventory: the reference's own listing is read on every
run. Behaviour, exit codes and environment are measured from `Gap/Cases/<upstream>.json`
(format in `Gap/Tools/Measure-BehaviourGap.ps1`'s help).

## 3. The item key rule

Every item has one key, `<area>:<upstream>:<item>`, or `<area>:csvkit:<tool>:<item>` for
an item of one of csvkit's tools.

- `<area>` is one of exactly five names: `options`, `features`, `exitcodes`, `environment`
  and `behaviour`.
- `<upstream>` is the upstream as `UpstreamVersions.json` spells it.
- `<item>` is the item as upstream names it: the option as written (long or short), the
  listing and feature (`builtins:length/1`, `verbs:nest`, `programs:csvcut`), the exit
  status, the environment variable, or the case name of `Gap/Cases/<upstream>.json`.
- A key is stable across runs and across versions. It never holds a measured value, a date
  or a line number, so the same thing has the same key in every file and every run.

| Area | Example keys |
| --- | --- |
| `options` | `options:fd:--hidden`, `options:fd:-H`, `options:csvkit:csvcut:--columns` |
| `features` | `features:jq:builtins:ascii/0`, `features:Miller:verbs:nest`, `features:csvkit:programs:csvsql` |
| `exitcodes` | `exitcodes:ripgrep:2` |
| `environment` | `environment:fd:LS_COLORS` |
| `behaviour` | `behaviour:fd:hidden-files`, `behaviour:csvkit:csvcut:select-columns` |

A finding's group key, `<area>:<upstream>:<cause-slug>` (section 7), uses the same area and
upstream names but is not an item key: it names a cause, never one item.

## 4. Area measurement

`<run>/measurements/<platform>/<area>.json`, written by the area's `Measure-*` tool, which
`Measure-GapAreas.ps1` runs: on Windows from `RunGapAnalysis.ps1`, on Linux and macOS from
`.github/workflows/gap-platforms.yml`, whose artifact `gap-measurements-<platform>` the run
downloads into that folder. `<run>/measurements/<area>.json` is read as a Windows one. It
gives every inventory item of the pinned releases exactly one state on one platform.

| Field | Type | Meaning |
| --- | --- | --- |
| `area` | string | The area name. |
| `targets` | object | `{ "<upstream>": "<version>" }` for every upstream measured. |
| `targetVersion` | string | The same as text: `fd v10.5.2, jq jq-1.8.1`. Every measurement of a run agrees on it. |
| `candidateCommit` | string | The full commit hash of the Snip tree measured. |
| `platform` | string | `windows`, `linux` or `macos`. |
| `references` | object | `{ "<upstream>": "<first --version line>" }` of each reference binary of the pinned version, or `null` for an upstream with none. |
| `reference` | string or `null` | The matched references joined with `; `, or `null` when none matched. |
| `referenceFallback` | string | Present only when some upstream had no reference: `"docs"` (options, answers from the documents) or `"none"` (the other areas, items unmeasured). |
| `fallbackUpstreams` | string[] | Present with `referenceFallback`: the upstreams that had no reference. |
| `measuredAt` | string | When the measurement finished, UTC time. |
| `items` | object[] | One entry per item. |
| `items[].key` | string | The item key. |
| `items[].state` | string | `match`, `gap`, `unmeasured` or `excluded`. |
| `items[].reason` | string or `null` | Required for `unmeasured` and `excluded`, from the vocabulary below; `null` otherwise. |
| `items[].expected` | string or `null` | What the reference or the documents answer. |
| `items[].actual` | string or `null` | What Snip answered. |
| `items[].evidence` | string or `null` | The command lines or case that show it, enough to reproduce a gap. |
| `items[].introducedIn` | string or `null` | `<upstream> <tag>` when a release diff says the item is new, else `null`. |
| `counts` | object | `match`, `gap`, `unmeasured`, `excluded`, `x`, `y`, all integers. |
| `reasons` | object | Optional: the number of unmeasured and excluded items per reason. |

`x` is `match`. `y` is `match + gap + unmeasured`. An `excluded` item counts in neither.

### Measurement status, the `-StatusFile` of `Measure-GapAreas.ps1`

`<run>/status-windows.json` on Windows, `status.json` in the `gap-measurements-<platform>`
artifact on Linux and macOS. Written by `Measure-GapAreas.ps1` with `ConvertTo-Json`.

| Field | Type | Meaning |
| --- | --- | --- |
| `platform` | string | `windows`, `linux` or `macos`. |
| `commit` | string | The commit measured. |
| `target` | object | `{ "<upstream>": "<version>" }` of the upstreams measured. |
| `references` | object | `{ "<upstream>": "<version line>" }`, `none` for an upstream with no reference. |
| `reference` | string | The matched references joined with `; `, or `none`. |
| `areas` | object | One property per selected area: `"X of Y"`, or `"not measured: <why>"`. |
| `failure` | string or `null` | Why the measurement stopped before any area (the build failed), or `null`. |

### Platforms, `<run>/platforms.json`

Written by `RunGapAnalysis.ps1` after every platform has reported. One property per
selected platform, each `{ "state", "reason", "reference", "areas" }`: `state` is
`measured` when any area's measurement arrived and `missing` otherwise; `reason` says why a
platform is missing (the dispatch failed, the run did not finish within
`-PlatformTimeoutMinutes`, the job left no measurement), or that a measured one's job did
not succeed, else `null`; `reference` and `areas` come from its status file, or `null`.

### Reasons

A reason is one of the words below. A reason ending in `:<...>` carries a value after the
colon: `platform:<os>` is written `platform:windows`. A tool that meets a case no reason
fits adds the reason here first.

| Reason | State | Areas | Meaning |
| --- | --- | --- | --- |
| `no-reference` | `unmeasured` | features, exitcodes, environment, behaviour | No reference binary of the pinned version was found (`SNIP_UPSTREAM_<NAME>` or `PATH`). |
| `no-case` | `unmeasured` | exitcodes, environment | No case in `Gap/Cases/<upstream>.json` reaches the exit status or sets the variable. |
| `no-probe` | `unmeasured` | any | The office has no probe for this item yet. |
| `not-an-option` | `excluded` | options | The documents pattern found text that is not an option; listed in `exclusions.json`. |
| `platform:<os>` | `excluded` | any | The item exists only on another platform; listed in `platform-exclusions.json`. |
| `decided:<ADR-nnnn>` | `excluded` | any | A decision recorded in that ADR keeps Snip different from the upstream; listed in an exclusions file. |

```json
{
  "area": "options",
  "targets": { "fd": "v10.5.2" },
  "targetVersion": "fd v10.5.2",
  "candidateCommit": "d15d115db0a1b2c3d4e5f60718293a4b5c6d7e8f",
  "platform": "windows",
  "references": { "fd": "fd 10.5.2" },
  "reference": "fd 10.5.2",
  "measuredAt": "2026-12-16T14:30:00Z",
  "items": [
    {
      "key": "options:fd:--hidden",
      "state": "gap",
      "reason": null,
      "expected": "exit 0",
      "actual": "exit 2: error: unexpected argument '--hidden'",
      "evidence": "fd --hidden | snip find --hidden",
      "introducedIn": null
    },
    {
      "key": "options:fd:--glob",
      "state": "match",
      "reason": null,
      "expected": "exit 0",
      "actual": "exit 0",
      "evidence": "fd --glob | snip find --glob",
      "introducedIn": null
    }
  ],
  "counts": { "match": 1, "gap": 1, "unmeasured": 0, "excluded": 0, "x": 1, "y": 2 }
}
```

With no matching reference, `references` holds `null` for the upstream and
`referenceFallback` is present:

```json
{
  "area": "behaviour",
  "targets": { "jq": "jq-1.8.1" },
  "targetVersion": "jq jq-1.8.1",
  "candidateCommit": "d15d115db0a1b2c3d4e5f60718293a4b5c6d7e8f",
  "platform": "linux",
  "references": { "jq": null },
  "reference": null,
  "referenceFallback": "none",
  "fallbackUpstreams": ["jq"],
  "measuredAt": "2026-12-16T14:31:00Z",
  "items": [
    {
      "key": "behaviour:jq:identity",
      "state": "unmeasured",
      "reason": "no-reference",
      "expected": null,
      "actual": "exit 0",
      "evidence": "jq . | snip json .",
      "introducedIn": null
    }
  ],
  "counts": { "match": 0, "gap": 0, "unmeasured": 1, "excluded": 0, "x": 0, "y": 1 },
  "reasons": { "no-reference": 1 }
}
```

## 5. Release diff

`release-<upstream>-<version>.json`, written by `Compare-UpstreamReleases.ps1 -Upstream
<upstream> -To <version>` (the release watch puts it in its own folder; a run keeps it in
`<run>/measurements/`). It compares the option and environment inventories of two releases
of one upstream, key by key. An item present in both with equal fields is not listed.

| Field | Type | Meaning |
| --- | --- | --- |
| `upstream` | string | The upstream. |
| `fromVersion` | string | The older release's tag, normally the pinned one. |
| `toVersion` | string | The newer release's tag. |
| `items` | object[] | One entry per changed key, sorted by `key`. |
| `items[].key` | string | The item key. |
| `items[].change` | string | `added`, `removed` or `changed`. |
| `items[].before` | object or `null` | The item's inventory entry in `fromVersion`; `null` for `added`. |
| `items[].after` | object or `null` | The item's inventory entry in `toVersion`; `null` for `removed`. |

```json
{
  "upstream": "fd",
  "fromVersion": "v10.5.2",
  "toVersion": "v10.6.0",
  "items": [
    {
      "key": "options:fd:--format",
      "change": "added",
      "before": null,
      "after": { "key": "options:fd:--format", "upstream": "fd", "program": "fd", "name": "--format" }
    }
  ]
}
```

`Write-GapFindings.ps1 -ReleaseDiff` files one `scope: newest` finding per area of a diff,
keyed `<area>:<upstream>:newest`, introduced in `<upstream> <toVersion>`.

## 6. Analyst report block

The last fenced `json` block of a gap analyst's reply. The run reads only that block.

| Field | Type | Meaning |
| --- | --- | --- |
| `analyst` | string | The agent's name, `gap-<area>`. |
| `area` | string | The area analysed. |
| `run` | string | The run stamp. |
| `groups` | object[] | One entry per cause. |
| `groups[].key` | string | The group key `<area>:<upstream>:<cause-slug>` (section 7): an existing finding's key when the group holds that finding's items, else a new key stable across runs. |
| `groups[].title` | string | The cause in one line, as a finding title. |
| `groups[].severity` | string | `Critical`, `High`, `Medium` or `Low` (section 7). |
| `groups[].introducedIn` | string or `null` | `<upstream> <tag>` of the release that introduced the cause's items, the oldest when they differ. |
| `groups[].items` | string[] | The item keys of the group. |
| `groups[].evidence` | string | What was measured and how to reproduce it. |
| `groups[].suggestion` | string | How to close the gap. |
| `groups[].touches` | string[] | The Snip project folders the fix would touch, such as `Snip.Fd.UnitLibrary`. Never a `Gap/` path. |
| `notes` | string | Anything the analyst wants the run to know; empty when nothing. |

Every item the measurement marks `gap` belongs to exactly one group. No group holds an item
that is not a `gap`.

```json
{
  "analyst": "gap-options",
  "area": "options",
  "run": "2026-12-16_1430",
  "groups": [
    {
      "key": "options:fd:hidden-file-options",
      "title": "fd's hidden-file options are missing",
      "severity": "High",
      "introducedIn": null,
      "items": ["options:fd:--hidden", "options:fd:--no-hidden"],
      "evidence": "fd --hidden exits 0; snip find --hidden exits 2.",
      "suggestion": "Parse --hidden and --no-hidden in Snip.Fd.UnitLibrary and pass them to Snip.Walk.UnitLibrary's hidden-file rule.",
      "touches": ["Snip.Fd.UnitLibrary", "Snip.Fd.UnitTests"]
    }
  ],
  "notes": ""
}
```

## 7. Gap finding

`Gap/Findings/GF-####-<slug>.md`, one file per cause, written from an analyst's group (or
from the release diff for `scope: newest`). `Gap/Findings/README.md` describes the folder and
`Gap/Findings/FINDING-TEMPLATE.md` is the file to copy.

Front matter, in this order:

| Field | Type | Meaning |
| --- | --- | --- |
| `id` | string | `GF-####`, four digits, never reused. |
| `title` | string | The cause in one line. |
| `area` | string | The area name. |
| `platform` | string | `windows`, `linux` or `macos`: the platform whose measurement filed it and whose re-measurement alone closes it. A finding without the field is `windows`; a `scope: newest` finding is `windows`. |
| `key` | string | The group key `<area>:<upstream>:<cause-slug>`, stable across runs, used with `platform` to match a later run's group to this finding. |
| `severity` | string | `Critical`, `High`, `Medium` or `Low`. |
| `status` | string | `open`, `closed` or `rejected`. |
| `scope` | string | `target` or `newest`. |
| `introduced-in` | string | `<upstream> <tag>` of the release that introduced the cause, or empty when unknown. |
| `opened` | string | The run stamp that filed it. |
| `closed` | string | The run stamp that closed it, or empty. |
| `regression` | boolean | `true` once a closed finding has reopened. |
| `items` | list | The item keys. |
| `touches` | list | The Snip project folders a fix would touch. Never a `Gap/` path. |
| `task` | string | The open task working on it, `BL-###`, or empty. |
| `tasks` | list | Every task ever filed for it, oldest first. |

Severity: **Critical** when an exit code or the output bytes differ on the upstream's
common path (its invocation with no options, or the options its README shows first).
**High** when an option, feature or exit code is missing outright. **Medium** when an
argument form, alias, message text or environment behaviour differs. **Low** for anything
else.

Sections, in this order: `Summary`, `Evidence`, `Suggestion`, `Measurements` (one line per
run: the stamp and how many of the items are still gaps), `Log`.

Statuses and closing:

- A finding is filed `open`, which means accepted. Claude files its tasks.
- A finding holds only its platform's own gaps: a gap on linux or macos that an
  earlier platform in the order windows, linux, macos measures as `gap` in the same run
  (or, when that platform was not measured, lists in an open finding) is left to that
  platform's finding, so one cause seen everywhere is one finding.
- It closes only when a run measures every one of its items as `match`, or as `excluded`
  with a reason the run states, on the finding's platform. Another platform's measurement
  never closes it, and it never closes because its task reached Done.
- A `closed` finding whose item measures `gap` again on its platform reopens:
  `status: open`, `regression: true`, `closed` emptied, and the run that saw it in the Log.
- Only Stewart sets `rejected`. A rejected finding gets no new tasks.
- There is no won't-fix status.

```markdown
---
id: GF-0001
title: fd's hidden-file options are missing
area: options
platform: windows
key: options:fd:hidden-file-options
severity: High
status: open
scope: target
introduced-in:
opened: 2026-12-16_1430
closed:
regression: false
items: [options:fd:--hidden, options:fd:--no-hidden]
touches: [Snip.Fd.UnitLibrary, Snip.Fd.UnitTests]
task: BL-042
tasks: [BL-042]
---
# GF-0001 - fd's hidden-file options are missing

## Summary

`snip find` does not know `--hidden` or `--no-hidden`, which fd v10.5.2 documents.

## Evidence

`fd --hidden` exits 0; `snip find --hidden` exits 2.

## Suggestion

Parse `--hidden` and `--no-hidden` in Snip.Fd.UnitLibrary and pass them to Snip.Walk.UnitLibrary's hidden-file rule.

## Measurements

- 2026-12-16_1430: 2 of 2 items are gaps.

## Log

- 2026-12-16_1430: Opened by gap-options.
- 2026-12-16_1430: Filed BL-042.
```

## 8. Scorecard and history

### Scorecard, `Gap/Scorecards/<yyyy-MM-dd_HHmm>.md`

One per run, named by its run stamp, covering every platform the run measured.
`Gap/Scorecards/README.md` describes the folder. Its fixed sections, in this
order:

| Section | Holds |
| --- | --- |
| `Run` | The candidate commit, the platforms measured, each missing platform with the reason from `platforms.json`, the pinned releases (`fd v10.5.2, jq jq-1.8.1`), the newest releases from `Baselines/newest.json` in the same form, and each platform's references (their `--version` first lines, or "documents" when none matched). |
| `Scores` | The headline, the lowest platform's overall score ("Overall: X of Y, P%, on `<platform>`, the lowest of ..."), with any missing platform named after it, so no platform hides behind another. Then a table, one row per area and an overall row, one column per platform: "X of Y, P% (change)", the change in percentage points since the last run on the same platform; "not measured" for an area a platform has neither measured nor carried; "missing" in a missing platform's column. |
| `Platforms` | One `### <platform>` table per measured platform, one row per area and an overall row: X, Y, the percentage, unmeasured, excluded, and the change. |
| `Against the newest version` | The newest releases, the lowest platform's newest score, and the same per-platform table computed as in section 10, "X of Y, P%". |
| `New gaps` | The findings this run opened, with id, title, severity and platform. |
| `Closed` | The findings this run closed. |
| `Regressions` | The findings this run reopened. |
| `Unmeasured by reason` | A table of area, platform, reason and count, for `unmeasured` and `excluded` items. |

A section with nothing to list says `None.`

```markdown
# Gap scorecard 2026-12-16_1200

## Run

- Commit: d15d115db0a1b2c3d4e5f60718293a4b5c6d7e8f
- Platforms: windows, linux
- Missing: macos (gap-platforms run 42 did not finish within 180 minutes)
- Target: fd v10.5.2
- Newest: fd v10.5.2
- Reference on windows: fd 10.5.2
- Reference on linux: fd 10.5.2

## Scores

Overall: 240 of 260, 92.3%, on linux, the lowest of windows, linux. Missing: macos (gap-platforms run 42 did not finish within 180 minutes).

| Area | windows | linux | macos |
| --- | --- | --- | --- |
| options | 250 of 260, 96.2% (+1.5) | 240 of 260, 92.3% (first run) | missing |
| overall | 250 of 260, 96.2% (+1.5) | 240 of 260, 92.3% (first run) | missing |

## Platforms

### windows

| Area | X | Y | % | Unmeasured | Excluded | Change |
| --- | --- | --- | --- | --- | --- | --- |
| options | 250 | 260 | 96.2 | 4 | 2 | +1.5 |
| overall | 250 | 260 | 96.2 | 4 | 2 | +1.5 |

### linux

| Area | X | Y | % | Unmeasured | Excluded | Change |
| --- | --- | --- | --- | --- | --- | --- |
| options | 240 | 260 | 92.3 | 4 | 2 | first run |
| overall | 240 | 260 | 92.3 | 4 | 2 | first run |

## Against the newest version

The newest releases are the pinned ones; the target figures are repeated.

Overall: 240 of 260, 92.3%, on linux, the lowest of windows, linux.

| Area | windows | linux | macos |
| --- | --- | --- | --- |
| options | 250 of 260, 96.2% | 240 of 260, 92.3% | missing |
| overall | 250 of 260, 96.2% | 240 of 260, 92.3% | missing |

## New gaps

- GF-0101 The one-file-system option is read differently (Medium, linux)

## Closed

None.

## Regressions

None.

## Unmeasured by reason

| Area | Platform | Reason | Count |
| --- | --- | --- | --- |
| options | windows | not-an-option | 4 |
| options | windows | platform:linux | 2 |
| options | linux | not-an-option | 4 |
| options | linux | platform:windows | 2 |
```

### History, `Gap/Scorecards/history.json`

An array with one entry per run and measured platform, oldest first. Each run appends one
entry per platform it measured, in the order windows, linux, macos; a missing platform
gets none.

| Field | Type | Meaning |
| --- | --- | --- |
| `stamp` | string | The run stamp. |
| `commit` | string | The candidate commit. |
| `platform` | string | `windows`, `linux` or `macos`. |
| `targetVersion` | string | The pinned releases, `fd v10.5.2, jq jq-1.8.1`. |
| `newestVersion` | string | The newest releases in the same form. |
| `areas` | object | One property per area measured on the platform: `{ "x": int, "y": int }`. |
| `overall` | object | `{ "x": int, "y": int }`, the sums across the platform's areas. |
| `newest` | object | `{ "x": int, "y": int }`, the platform's overall score against the newest version. |

```json
[
  {
    "stamp": "2026-12-16_1430",
    "commit": "d15d115db0a1b2c3d4e5f60718293a4b5c6d7e8f",
    "platform": "windows",
    "targetVersion": "fd v10.5.2, jq jq-1.8.1",
    "newestVersion": "fd v10.6.0, jq jq-1.8.1",
    "areas": { "options": { "x": 250, "y": 260 }, "features": { "x": 60, "y": 62 } },
    "overall": { "x": 310, "y": 322 },
    "newest": { "x": 309, "y": 326 }
  }
]
```

## 9. Dashboard data

`data.json`, written by `Export-GapDashboardData.ps1` and published beside the
dashboard page.

| Field | Type | Meaning |
| --- | --- | --- |
| `generated` | string | When the file was written, UTC time. |
| `target` | string | The pinned releases from `UpstreamVersions.json`, `fd v10.5.2, jq jq-1.8.1`. |
| `newest` | string | The same with each upstream's newer release from `Baselines/newest.json`, `fd v10.6.0, jq jq-1.8.1`. |
| `latest` | object or `null` | The last `history.json` entry. |
| `platforms` | object | One property per platform in `history.json`, in the order windows, linux, macos: that platform's newest entry. |
| `lowest` | object or `null` | `{ "platform": string, "stamp": string, "x": int, "y": int }`: the `platforms` entry with the lowest overall score, the dashboard's headline; a platform whose overall `y` is 0 is passed over. |
| `history` | object[] | The whole of `history.json`. |
| `open` | object[] | Every `open` finding. |
| `open[].id` | string | `GF-####`. |
| `open[].title` | string | The finding's title. |
| `open[].area` | string | Its area. |
| `open[].platform` | string | Its platform, `windows` when the finding has none. |
| `open[].severity` | string | Its severity. |
| `open[].scope` | string | `target` or `newest`. |
| `open[].introducedIn` | string or `null` | Its `introduced-in`, or `null` when empty. |
| `open[].suggestion` | string | Its Suggestion section. |
| `open[].items` | integer | How many item keys it lists. |
| `open[].tasks` | string[] | Its `tasks`. |
| `open[].url` | string | The finding's page on GitHub. |
| `closed` | object[] | Findings closed in the last 5 runs (distinct stamps in `history.json`), with the same fields as `open`. |
| `regressions` | object[] | Open findings with `regression: true`, with the same fields as `open`. |
| `release` | object or `null` | `{ "version": string, "newGaps": int }` when any upstream has a release newer than its pin: `version` lists those releases (`fd v10.6.0`), `newGaps` counts the open `scope: newest` findings introduced in one of them; else `null`. |

```json
{
  "generated": "2026-12-16T15:00:00Z",
  "target": "fd v10.5.2, jq jq-1.8.1",
  "newest": "fd v10.6.0, jq jq-1.8.1",
  "latest": {
    "stamp": "2026-12-16_1430",
    "commit": "d15d115db0a1b2c3d4e5f60718293a4b5c6d7e8f",
    "platform": "windows",
    "targetVersion": "fd v10.5.2, jq jq-1.8.1",
    "newestVersion": "fd v10.6.0, jq jq-1.8.1",
    "areas": { "options": { "x": 250, "y": 260 } },
    "overall": { "x": 250, "y": 260 },
    "newest": { "x": 249, "y": 263 }
  },
  "platforms": {
    "windows": {
      "stamp": "2026-12-16_1430",
      "commit": "d15d115db0a1b2c3d4e5f60718293a4b5c6d7e8f",
      "platform": "windows",
      "targetVersion": "fd v10.5.2, jq jq-1.8.1",
      "newestVersion": "fd v10.6.0, jq jq-1.8.1",
      "areas": { "options": { "x": 250, "y": 260 } },
      "overall": { "x": 250, "y": 260 },
      "newest": { "x": 249, "y": 263 }
    }
  },
  "lowest": { "platform": "windows", "stamp": "2026-12-16_1430", "x": 250, "y": 260 },
  "history": [
    {
      "stamp": "2026-12-16_1430",
      "commit": "d15d115db0a1b2c3d4e5f60718293a4b5c6d7e8f",
      "platform": "windows",
      "targetVersion": "fd v10.5.2, jq jq-1.8.1",
      "newestVersion": "fd v10.6.0, jq jq-1.8.1",
      "areas": { "options": { "x": 250, "y": 260 } },
      "overall": { "x": 250, "y": 260 },
      "newest": { "x": 249, "y": 263 }
    }
  ],
  "open": [
    {
      "id": "GF-0001",
      "title": "fd's hidden-file options are missing",
      "area": "options",
      "platform": "windows",
      "severity": "High",
      "scope": "target",
      "introducedIn": null,
      "suggestion": "Parse --hidden and --no-hidden in Snip.Fd.UnitLibrary and pass them to Snip.Walk.UnitLibrary's hidden-file rule.",
      "items": 2,
      "tasks": ["BL-042"],
      "url": "https://github.com/StewartScottRogers/Snip/blob/gap/Gap/Findings/GF-0001-fds-hidden-file-options-are-missing.md"
    }
  ],
  "closed": [],
  "regressions": [],
  "release": { "version": "fd v10.6.0", "newGaps": 3 }
}
```

## 10. Against the newest version

The score against the newest releases is computed from the pinned releases' measurements
and the release diffs (section 5) of the upstreams with a newer release; nothing is
measured against a newer release itself. A diff counts only when its `<upstream>
<toVersion>` is one of the newest releases.

For every area:

- **Y** is the items the run did not measure `excluded` whose key no diff removes, plus
  the keys the diffs add to the area.
- **X** is the items the run measured `match` whose key no diff removes or changes.
- Items a diff adds count as gaps: in Y, never in X. Removed items leave both.

The diffs cover options and environment only; features, exit codes and behaviour keep
their target figures until the pin moves.

The overall score against the newest version is the sum of X over the sum of Y across the
areas, computed per platform and recorded as `newest` in that platform's `history.json` entry.
