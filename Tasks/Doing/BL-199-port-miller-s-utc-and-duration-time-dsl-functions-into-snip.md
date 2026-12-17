---
id: BL-199
title: Port Miller's UTC and duration time DSL functions into Snip.Miller.Dsl.Functions
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-178, BL-188]
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Time, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Time]
requirement: none
created: 2026-12-17
completed:
---
# BL-199 — Port Miller's UTC and duration time DSL functions into Snip.Miller.Dsl.Functions

## Goal

Snip.Miller.Dsl.Functions implements Miller's time functions that need no time zone, each giving mlr 6.24.0's answer: datediff dhms2fsec dhms2sec fsec2dhms fsec2hms gmt2nsec gmt2sec hms2fsec hms2sec nsec2gmt nsec2gmtdate sec2dhms sec2gmt sec2gmtdate sec2hms strfntime strftime strpntime strptime sysntime systime systimeint upntime uptime.

## Context

Split from BL-174. Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027), so its Go source at tag v6.24.0 (pkg/bifs) may be read and translated; the pinned mlr 6.24.0 binary decides the right answer (ADR-0002): measure before pinning output, with mlr -n put 'end{print ...}'. BCL only. ADR-0075 lays out the parts; values come from Snip.Miller.Records (MillerValue, MillerMap). strftime/strfntime and strptime/strpntime with Miller's format letters (including %1S..%9S, %j, %s, %N and the fractional-second forms), written by hand as a formatter and parser the local-time task reuses. systime, systimeint, sysntime, uptime and upntime read the injected TimeProvider. datediff and the dhms/hms/sec2* conversions with Miller's sign and rounding rules. Register them in the Time/ registrar file BL-188 laid down.

## Acceptance criteria

- [ ] Every function this task names is registered and callable through the name table with Miller's arity.
- [ ] Each function has unit tests whose expected values were measured with mlr -n put 'end{print ...}' on the pinned binary, including absent and empty inputs and type errors ((error)).
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary passes every gate for the code under Time/.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: da9ea39f fae3d59f 83f679eb.
