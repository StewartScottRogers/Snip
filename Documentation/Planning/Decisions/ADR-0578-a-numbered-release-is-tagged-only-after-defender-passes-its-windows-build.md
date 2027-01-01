# ADR-0578: A numbered release is tagged only after Defender passes its Windows build

- Status: Accepted
- Date: 2026-12-28
- Decided by Claude under Stewart's delegation
- Task: BL-1011

## Context

Microsoft Defender (signatures 1.469.1.0) names `Snip.Csvkit.Sqlite.UnitLibrary.dll` of the win-x64 `v0.1.0-preview.5` package
`Trojan:Win32/Wacatac.B!ml`, a machine-learning detection, and blocks it. `snip csv` and `snip --help` then failed. One earlier
detection of the same file, while the package was being installed, was named `Trojan:Win32/Wacatac.H!ml`.

## What was found about its origin

The tag (commit `ecb9c9e606d4d2aea22aeab31c57bf94888314b3`) was cloned and packed on a developer's computer with SDK 10.0.405,
the version `global.json` names and the release run had installed (its log does not say which 10.0 SDK compiled), and with the
win-x64 command of `release.yml`, with `GITHUB_ACTIONS=true` so that paths are mapped as in the release run. Defender blocked that build too, with `Trojan:Win32/Wacatac.B!ml`: first the file `crossgen2` wrote to
`obj/Release/net10.0/win-x64/R2R/`, then its copy in `publish/`. `dotnet pack` failed on it.

- Our source and the stock SDK are enough to produce a file Defender blocks. Nothing particular to the release run is needed.
- Whether the local file and the released file hold the same bytes is not established: Defender blocked the local one before it
  could be compared, and nothing was excluded or restored to get at it.
- The file named is the ReadyToRun compilation of the library (`PublishReadyToRun` in `Snip.Console.csproj`).

## Decision

- A detection is reported to Microsoft as a false positive; that is Stewart's to send. No Defender exclusion is added, nothing is
  restored from quarantine, and neither code nor build settings are changed to get past a detection.
  For the `preview.5` detection above, Stewart decided on 2026-12-29 to send no report (BL-1012).
- Before a numbered tag is pushed, whoever makes the release packs the commit to be tagged on a Windows computer with Defender's
  real-time and cloud protection on, as `release.yml` packs `win-x64` and `win-arm64`, and confirms that the packs succeed and
  Defender records no detection. A dry run of `release.yml` on the same commit gives the packages the release run would make;
  those are scanned there too. If Defender blocks a file, the tag waits until the report is answered and the check, repeated, passes.
- `snip --help` and `snip --ai-help` list every command even when one command's library cannot be loaded, and say which one
  (`CommandLoading` in `Snip.Cli`). The command itself still cannot run.

## Consequences

- The check is made by hand; no script or workflow enforces it. A detection that rests on machine learning can change with the
  next signatures, so a pass holds for the signatures it was made with.
- The rolling `preview`, rebuilt on every push to `master`, is not checked.
