# Glossary

One term, one meaning, one name in code. When code or a document uses one of these
terms, it means exactly what is written here; when a concept below needs naming in code,
it uses the name in the "Name in code" column.

## Ports and commands

Terms from the root `CLAUDE.md` and `UpstreamVersions.json`.

| Term | Meaning | Name in code |
| --- | --- | --- |
| Upstream | One of the ten utilities Snip ports: fd, ripgrep, fzf, duff, gdu, eza, bat, csvkit, jq and Miller. One upstream's projects never reference another's (ADR-0004); code two ports need goes in `Shared/`. `snip diff` is compared with GNU diff, pinned under `oracles`, whose source is not used. | the key in `UpstreamVersions.json`; the folder `Original/<Upstream>/` |
| Pinned release | The upstream release a port is measured against: the oracle for its options, bytes and exit codes. Only a deliberate change to `UpstreamVersions.json` moves it. | `version` in `UpstreamVersions.json` |
| Port | The C# reimplementation of one upstream, as a `snip` subcommand that takes the upstream's own options and produces its bytes and exit codes (ADR-0002). | `Snip.<Upstream>.UnitLibrary` and its parts |
| Subcommand | The `snip` word that reaches one port: `find`, `search`, `fuzzy`, `duplicates`, `disk`, `list`, `view`, `csv`, `json`, `data`, `diff`. Snip's own options are only `snip --help`, `--version` and `--ai-help`. | `command` in `UpstreamVersions.json`; an `ISnipCommand` |
| Command | The object that runs one subcommand, held by the port's `Snip.<Upstream>.UnitLibrary`, which wires its parts. | `ISnipCommand` |
| Command catalogue | The list of every command, one line per entry, that every host reaches the ports through. | `CommandCatalogue` in `Snip.Composition.UnitLibrary` |
| Not yet ported | The answer of a command that is not ported yet: a message on standard error and exit 2. Nothing is described as working before it does. | `NotYetPorted.Report` |
| Host | A project that exposes the commands to a caller and holds little logic of its own: `Snip.Console` (the `snip` executable), `Snip.Api` and `Snip.Mcp` (the `snip-mcp` executable). | `Snip.Console`, `Snip.Api`, `Snip.Mcp` |
| Licence intake | Confirming and recording an upstream's licence before any of its source is read (ADR-0003). eza is EUPL-1.2, so `Snip.Eza` is reimplemented from its documentation and observed behaviour only. | none (an ADR and a task) |
| Vertical slice | `snip find` working end to end through all three hosts, with a differential test against fd and one verified cookbook recipe, before work fans out to every upstream (ADR-0005). | none (a milestone) |

## Testing

Terms used by the test projects. The method is in [Adversarial testing](Adversarial-Testing.md).

| Term | Meaning | Name in code |
| --- | --- | --- |
| Adversarial black-box test | A unit test that attacks a library through its public surface only, with input chosen to break it - a boundary, malformed input, an invalid partition, or an unusual order, timing or concurrency - and checks the answer against an oracle: the pinned upstream release where the behaviour shows on the command line, otherwise the specification and the library's documented contract. | none (a test written to the method) |
| Differential test | An Integration test that runs a `snip` subcommand and its pinned upstream binary on the same fixture and compares exit code, standard output and standard error byte for byte. See [Differential testing](Differential-Testing.md). | `Snip.Conformance.UnitLibrary`; the `SNIP_UPSTREAM_*` variables |
| Integration test | A test that touches something real outside the process: the disk beyond a temporary directory it creates and deletes, a child process such as a pinned upstream binary, or the OS. It carries `[TestCategory("Integration")]`, lives only in an IntegrationTests project, and is skipped by the fast run. `Directory.Build.props` fails the build when that rule is broken. | `TestCategory("Integration")` |
| IntegrationTests project | The test project that holds an area's Integration tests and nothing else, named `Snip.<Area>.IntegrationTests`. A `*.UnitTests` project holds no Integration test; coverage is measured without IntegrationTests projects. | `Snip.<Area>.IntegrationTests` |
| Quality gates | 100% line coverage, 100% branch coverage, cyclomatic complexity at most 10 per method and CRAP at most 30, for every `*.UnitLibrary`, `Snip.Console`, `Snip.Api` and `Snip.Mcp`. Complexity is enforced at build time; the rest by `Measure-CodeQuality.ps1`. | `CodeMetricsConfig.txt`, `Measure-CodeQuality.ps1` |
| Test diagnostics | The labelled lines every test writes to its output. See [Test diagnostics](Test-Diagnostics.md). | `TestDiagnostics`, `TestDiagnosticsHooks` |

## The audit office

Terms used by the independent audit office under `Audit/`, worded as
`Audit/Scorecards/README.md` words them.

| Term | Meaning | Name in code |
| --- | --- | --- |
| Auditor fingerprint | The hash of the auditor definitions that ran in an audit, recorded in its scorecard so a changed auditor is visible. | `Audit/Tools/Get-AuditorFingerprint.ps1` |
| Catch rate | The planted defects an auditor caught over the planted defects assigned to it in one audit. | none (a scorecard column) |
| Finding | One issue an auditor reported, kept as one file `Audit/Findings/AF-####-<slug>.md`; `AF-####` is its ID. | `AF-####` |
| Key | A finding's stable dedupe string, `<auditor>:<where>:<what>:<kind>`, written by the auditor and never containing a line number, so the same issue found again maps to the same finding. | none (a line of the finding) |
| Planted defect | A known defect the seeder puts into the audited tree before an audit, to show whether an auditor would catch it. | none (a catalogue entry) |
| Re-audit | An auditor rerunning a finding's reproduction; a finding closes only when a re-audit confirms the fix. | `reaudits` in an auditor's report |
| Reliable | Said of an auditor in one audit when it caught every planted defect assigned to it, returned a parseable report and did not write to the audited tree; the findings of an auditor that is not reliable are flagged unreliable in that scorecard. | none (a scorecard column) |
| Scorecard | The fixed-format summary of one audit, kept as `Audit/Scorecards/yyyy-MM-dd_HHmm.md`. | none (a file) |

## The gap analysis office

Terms used by the gap analysis office under `Gap/`, which measures each port against its
pinned upstream release: options, exit codes, environment variables and behaviour.

| Term | Meaning | Name in code |
| --- | --- | --- |
| Analyst | A read-only agent, one per area, that reads a run's measurement of its area, groups the gaps by cause, suggests where in Snip to close each cause, and ends with one report block. | `.claude/agents/gap-<area>.md`; the report is `<run>/reports/gap-<area>.md` |
| Excluded | The state of an item that does not apply, with a reason (for example `platform:<os>`); it counts in neither X nor Y. | `excluded` (`items[].state`) |
| Gap | The state of an item Snip does not match; it counts in Y but not in X. | `gap` (`items[].state`) |
| Gap finding | One cause of one or more gaps, kept as one file `Gap/Findings/GF-####-<slug>.md`, filed `open`, closed only when a run measures every one of its items as match or excluded. | `GF-####`; written by `Gap/Tools/Write-GapFindings.ps1` |
| Item | One thing an upstream has in one area - an option, exit code, environment variable or behaviour case - listed in the upstream inventory and given one state per measurement. | `items[]` |
| Item key | An item's stable name, `<area>:<item>[:<facet>]`, the same in every file, run and version and never holding a value, date or line number. | `items[].key` |
| Match | The state of an item where Snip behaves as the upstream does; it counts in X and Y. | `match` (`items[].state`) |
| Measurement | One area's result in one run: every item of the pinned release's inventory with exactly one state on one platform, and the counts X and Y. | `<run>/measurements/<area>.json`, written by the area's `Gap/Tools/Measure-*` tool |
| Newest version | The latest release of an upstream, recorded by the release watcher; a newer one than the pinned release waits for a deliberate re-pin. | none (a release watch result) |
| Reference binary | The real upstream executable a probe compares Snip with, used only when its version report names the pinned release; otherwise the measurement falls back to the release's documents. | the `SNIP_UPSTREAM_*` variables |
| Regression | A closed gap finding whose item measures gap again; it reopens with `regression: true`. | `regression` (finding front matter) |
| Release diff | The item-by-item comparison of two releases' inventories of one upstream: what was added, removed or changed. | written by `Gap/Tools/Compare-UpstreamReleases.ps1` |
| Unmeasured | The state of an item the office cannot measure yet, with a reason (for example `no-probe`); it counts in Y but not in X, so it lowers the score. | `unmeasured` (`items[].state`) |
| Upstream inventory | What an upstream has in one area for one release, read from that release; it holds no measurement. | none (an inventory file) |
