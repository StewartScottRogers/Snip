# Planted defects

The audit office measures each auditor by planting known defects in a throwaway copy of the code
before an audit and counting how many each auditor finds: its **catch rate**. An auditor that
misses its planted defects has its findings flagged unreliable on the scorecard.

**Auditors must never read this folder** - not the catalogue, not this README beyond this line.
`Audit/Instructions/Auditor-Rules.md` forbids it, and the seeder deletes the folder from the tree
the auditors audit. Dark factory lanes cannot read it either: the PreToolUse hook refuses them
every audit path.

## What is here

- `Catalogue.md.b64` - the catalogue, base64-encoded so that its text never appears in a search
  of the repository. **Snip has none yet**: Curl's catalogue planted curl-specific defects
  (protocol parsers, TLS, transfers) and was not carried over. Until one is written,
  `Read-PlantedCatalogue.ps1` exits 1 saying so, and the seeder plants nothing and lists every
  auditor as `unseeded`, which the scorecard reports.
- `Read-PlantedCatalogue.ps1` - prints the decoded catalogue. `-Encode <file.md>` writes
  `Catalogue.md.b64` from an edited copy; edit the decoded copy outside the repository, never
  commit it decoded.

## Writing the catalogue

At least three defects per auditor (quality, security, conformance, truthfulness, process),
each with an `id` (`PD-###`), the auditor and finding kind it tests, what the defect is, how to
plant it in general terms (a pattern to find and a change to make, so it still applies as the
code moves on), whether the solution still builds, and how a correct finding is recognised.
Examples that fit Snip: an exact `Assert.AreEqual` weakened to `Assert.IsNotNull` (quality); a
`Regex` built from a user pattern without `NonBacktracking` (security); an option of a ported
command that changes its exit code from the upstream's (conformance); an ADR or `--help` line
that states a default the code no longer has (truthfulness); a run log with a task claimed
repeatedly (process).

## How it is used

The `audit-seeder` agent (`.claude/agents/audit-seeder.md`) decodes the catalogue, picks the
defects for one audit with a seed - at least one per auditor - and plants them in a detached
worktree at the audited commit (process defects go in a copy of the log folder, never the real
one). It plants nothing in the files `RunAudit.ps1` tells it to avoid - those named by accepted
findings whose tasks are all Done, which wait on a re-audit a plant there would set aside -
drawing another entry, or listing the auditor as `unseeded`, when an entry fits only such files.
It deletes `Audit/PlantedDefects/`, `Audit/Findings/` and `Audit/Scorecards/` from that
worktree, commits it as `Audit baseline` on no branch, and writes a manifest of what it planted
outside the worktree, which only the audit runner's own steps read: `RunAudit.ps1`'s manifest
check, `Write-AuditFindings.ps1` and `Write-AuditScorecard.ps1`.

A plant must be observable by the method of the auditor it is planted for. The manifest check
rejects a conformance plant whose trigger uses an option
`Audit/Tools/Invoke-DifferentialConformance.ps1 -ListExcluded` names for that upstream (such as
`snip find -x`), since the differential tool never generates it. A plant the method can reach
but an auditor missed stays a miss: the auditor's method is strengthened, never the plant
removed.
