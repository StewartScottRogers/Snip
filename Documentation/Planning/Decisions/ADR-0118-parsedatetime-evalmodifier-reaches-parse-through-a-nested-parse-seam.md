# ADR-0118: parsedatetime's _evalModifier reaches Calendar.parse through a nested-parse seam

Status: Accepted. Decided by Claude under Stewart's delegation, 2026-12-17 (BL-230).

## Context

parsedatetime 2.6's `Calendar._evalModifier` (`__init__.py` lines 761-1015) calls `self.parse(...,
VERSION_CONTEXT_STYLE)` in four branches: `eod` before a weekday, text before a relative weekday
(`one day before thursday`), a lone `CRE_TIME` word (`next noon`), and any other text before or after
the modifier (`3 days ago` parses `-3.0 days`). `Calendar.parse` itself loops over the partial parses,
`_partialParseModifier` among them, so the two are mutually recursive. BL-230 ports `_evalModifier`;
BL-231, which depends on it, ports `parse`. The tasks run in that order, so `_evalModifier` must compile
and be fully covered before `parse` exists.

## Decision

- `ParseDateTimeCalendar.NestedParse` (internal, in `Calendar/ParseDateTimeCalendarModifiers.cs`) is the
  `self.parse(s, sourceTime, VERSION_CONTEXT_STYLE)` `_evalModifier` calls: a delegate returning the
  value and the sub-parse's `pdtContext`. It raised `NotImplementedError` until `parse` was
  ported; since BL-231 it defaults to the ported `Calendar.parse`.
- BL-231 sets it to the ported `parse` when it lands (its `touches` and acceptance criteria say so) and
  pins the branches end to end.
- Unit tests of `_evalModifier` set a fake that records the text and source it was given and answers a
  fixed time and accuracy, so every branch is pinned against the source lines now.

## Consequences

`_evalModifier` is ported literally and held to the coverage gate without waiting for `parse`. The seam
stays after BL-231 as the place the recursion is closed; nothing outside the library sees it.
