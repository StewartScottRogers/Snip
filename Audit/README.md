# Audit office

The audit office is a team of independent AI auditors that, from time to time, audit the
dark factory and the code it produced for gaps in quality, security, conformance,
truthfulness and process. Speed, memory and binary size are not audited: Snip only has to
behave as its pinned upstreams do (ADR-0002), and performance counts only when it breaks
behaviour - a hang or a blow-up on hostile input - which the conformance and security auditors
check. The factory checks its own work; the office exists so that something that did not write
the code, and cannot be changed by what did, checks it too. The office was carried over from
Curl's and adapted to Snip's ten upstreams.

## Folder map

| Path | What it holds |
| --- | --- |
| `Guard/` | `Test-AuditPathsUntouched.ps1`, the CI audit guard: fails `CI` when `work/dark-factory` changes an audit path or a guard. `Test-GuardHooks.ps1`: every hook in `.claude/settings.json` starts, and the audit guard hook refuses a lane, on each platform. |
| `Instructions/` | Each auditor's method (`Quality.md`, `Security.md`, `Conformance.md`, `Truthfulness.md`, `Process.md`), the rules every auditor follows (`Auditor-Rules.md`) and the finding, report and scorecard formats (`Report-Format.md`). |
| `PlantedDefects/` | The catalogue of known defects the seeder plants before an audit, to measure each auditor's catch rate - stored encoded (`Catalogue.md.b64`) so no search of the repository returns it - with `Read-PlantedCatalogue.ps1`. Snip has no catalogue yet; see its README. |
| `Findings/` | One file per finding, `AF-####-*.md` from `FINDING-TEMPLATE.md`, with severity, evidence and a reproduction. A finding closes only on evidence: its auditor's re-audit backed by the run's own mechanical rerun, a reliable auditor or two re-audits running; or as a duplicate, or by Stewart; a finding about one past run's cost (`cost-outlier`) closes, without a re-audit, at the first audit after all its tasks are Done. |
| `Scorecards/` | One scorecard per audit, `yyyy-MM-dd_HHmm.md`, in a fixed format so trends show, with each auditor's catch rate and a fingerprint of the auditor definitions it ran with. |
| `Tools/` | Audit tooling: `Get-AuditorFingerprint.ps1`, `Invoke-MutationTest.ps1`, `Find-WeakTests.ps1`, `Find-BooleanNameMismatches.ps1`, `Find-HelpDefaultMismatches.ps1`, `Find-AdrNumberMismatches.ps1`, `Find-SecretsInDiagnostics.ps1`, `Invoke-DifferentialConformance.ps1` (a snip subcommand against its pinned upstream binary), `Measure-FactoryProcess.ps1`, `Write-AuditFindings.ps1`, `Write-AuditScorecard.ps1`, `New-TasksFromAcceptedFindings.ps1`, `Test-AuditDue.ps1`, and `Fixtures/` for their self-tests (`-SelfTest`). Not product code, not held to the coverage gates. |
| `Triage.md` | How findings become Snip tasks: the Cookbook Author accepts or rejects each (Stewart, for the matters that are his), then `New-TasksFromAcceptedFindings.ps1` files a task for each accepted one, and a `Re-fix` task when a fix did not hold. |
| `RunAudit.cmd`, `RunAudit.ps1`, `RunAudit.sh` | Run an audit end to end, in a herdr tab (`-NewTab`); `-DryRun` prints the plan, `-SelfTest` checks the runner. |
| `../.claude/agents/audit-*.md` | The auditor agents: `audit-quality`, `audit-security`, `audit-conformance`, `audit-truthfulness`, `audit-process`, and `audit-seeder`, which plants the defects. |

## Independence

**Audit paths.** `Audit/` and `.claude/agents/audit-*` are audit paths, and so are the gap
analysis office's `Gap/` and its gap analyst agents `.claude/agents/gap-*`: every guard below
protects all four alike, so the factory can neither read nor move the yardstick it is measured
by.

**Interactive only.** Every task that writes to an audit path is interactive only: it carries
`lane: no`, or touches an audit path, so `task-board.ps1` never offers it to a dark factory lane
and refuses a lane that tries to claim or file one. An interactive session runs it by name,
`/task-run BL-###`.

**The hook.** Every dark factory process carries `SNIP_DARK_FACTORY_LANE`. While it is set, the
PreToolUse hook `.claude/hooks/guard-audit-paths.ps1` refuses any tool call that reads or
changes an audit path, so a lane cannot read the planted defects, the auditors' instructions or
the gap office's measurements, nor edit them. `settings.json` starts it through `sh` with
`powershell` or else `pwsh`, and refuses a lane outright when neither is on PATH, so it holds on
Windows, Linux and macOS; `Guard/Test-GuardHooks.ps1` proves that on all three in the `CI`
workflow's `guard-hooks` job.

**The CI guard.** `Guard/Test-AuditPathsUntouched.ps1` fails the `CI` workflow's
`audit-guard` job whenever `work/dark-factory` carries a change of its own to an audit path,
or to one of the guards themselves: the hook, `.claude/settings.json`, `ci.yml` and
`task-board.ps1`. CI runs `master`'s copy of the script, `master` requires the check, and a red
run blocks the shift-end merge; the CI watch files the failure as an interactive-only task.

**The `audit` branch.** Audit work is done on the `audit` branch, cut from `master`, never on
the factory's branch. It reaches `master` only through a pull request, which an interactive
session merges once CI is green on all three platforms (Stewart's standing exception, in
CLAUDE.md); a dark factory lane never does. The factory branch then takes it by merging
`master`.
