# ADR-0195 — The csvkit and duff differential tests run in a Linux container

- **Status:** Accepted
- **Date:** 2026-12-22
- **Decided by:** Claude under Stewart's delegation (BL-513)

## Context

csvkit and duff publish no binary, so `Get-UpstreamBinaries.ps1` cannot supply them (ADR-0015), and their
differential tests ended Inconclusive. ADR-0066 and ADR-0032 took both ports from source until an installation
exists. The repository's scripts and lanes run no Python and build no C.

## Decision

- **`Sandbox/upstream-containers/Test-CsvkitAndDuff.ps1` builds an image and runs `Conformance/Csvkit` and
  `Conformance/Duff` in it.** The harness starts both upstreams there as ordinary child processes and is unchanged.
  Python and the C compiler exist only inside the image.
- **Everything the answer depends on is pinned:** CPython 3.14.11 (ADR-0077), csvkit 2.2.0 and every package it
  needs in `csvkit-requirements.txt`, duff's 0.5.2 commit by SHA-256, and the SDK `global.json` names.
- **The image runs in the `en_US.UTF-8` locale**, whose number format the port gives (ADR-0163).
- **duff is started through `duff-as-typed.sh`.** getopt's messages begin with the name a program was started by; the
  harness starts it by full path, and the wrapper gives it the name `duff`, as typing it does.
- **The checkout is mounted read-only and copied inside**, so no Linux build output lands in it.
- **A skipped or Inconclusive test fails the run**, so a missing upstream cannot look like a pass.
- It is run by hand, not by CI: a run builds the solution's console again and needs Docker.

## Consequences

- ADR-0066's and ADR-0032's source reading now has a measurement behind it: a new csvkit or duff case is checked by
  running the script.
- **Linux results prove nothing about csvkit's Windows-only behaviour**: its argument expansion (BL-224, ADR-0175),
  `ntpath` names, CR LF output and Windows error texts are still taken from source.
- The image's Python uses Debian's SQLite 3.46.1, while the SQL port was measured against 3.50.4, so a csvsql or
  sql2csv difference may be SQLite's version. No differential test covers those two tools yet.
