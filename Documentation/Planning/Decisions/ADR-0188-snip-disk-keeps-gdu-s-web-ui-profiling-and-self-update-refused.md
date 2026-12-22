# ADR-0188 — snip disk keeps gdu's web UI, profiling and self-update refused

- **Status:** Accepted
- **Date:** 2026-12-22
- **Decided by:** Stewart (BL-277, BL-284)

## Context

gdu 6.0.0's `--web` serves its web UI over HTTP, `--enable-profiling` serves Go's profiler on
localhost:6060, and `--self-update` downloads a release from GitHub. ADR-0132 refused all three,
because Snip never touches the network, and left changing that rule to Stewart.

## Decision

All three stay refused, for good. `snip disk` opens no socket, a loopback one included, and
downloads nothing. BL-277 and BL-284 were put to Stewart together, and the answer was "keep both
refused".

- The refusal stays at the point gdu would act on the option, with exit 2, but no longer says "not yet
  ported", which suggested they were coming: `snip disk: <option> is not supported, by design: Snip
  never touches the network.` (`GduRefusedOptions`). A refused option is reported before one not yet
  ported at the same point.
- `snip --ai-help` lists the three apart from the options that are still to be ported.

## Consequences

The web UI is not ported, and no task for it remains. Someone who wants it, or the profiler, runs
gdu itself. A new Snip comes from Snip's own releases, not from gdu's updater.
