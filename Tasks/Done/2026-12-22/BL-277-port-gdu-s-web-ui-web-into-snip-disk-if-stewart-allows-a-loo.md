---
id: BL-277
title: Port gdu's web UI (--web) into snip disk, if Stewart allows a loopback socket
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-088]
touches: [Original/Gdu/Snip.Gdu.Web.UnitLibrary, Original/Gdu/Snip.Gdu.Web.UnitTests, Original/Gdu/Snip.Gdu.UnitLibrary/GduUnportedOptions.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduAiHelp.cs]
requirement: none
created: 2026-12-18
completed: 2026-12-22
---
# BL-277 — Port gdu's web UI (--web) into snip disk, if Stewart allows a loopback socket

## Goal

snip disk --web serves gdu 6.0.0's web UI, or stays refused with the reason recorded, as Stewart decides.

## Context

gdu is MIT (Documentation/Product/Upstreams/Gdu.md); its Go source at tag v6.0.0 may be read, and the pinned gdu 6.0.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Today snip disk answers this through GduUnportedOptions (ADR-0132, BL-088): remove its line there when it is ported, and list the option in GduAiHelp. --web (with --web-listen, --web-open, web.browser) serves HTTP on localhost; Snip never touches the network (root CLAUDE.md), so ADR-0132 keeps it refused. Stewart decides whether a loopback-only listener is allowed; only then can a lane build it on System.Net.HttpListener or sockets.

## Acceptance criteria

- [x] Stewart has decided whether snip disk may listen on a loopback socket, recorded in an ADR.
- [x] If allowed: snip disk --web --web-listen 127.0.0.1:<port> -n t serves the pages the pinned gdu serves for fixture t; if not, the ADR says why --web stays refused.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

- Stewart decided on 2026-12-22: "keep both refused" (ADR-0188). Only recording it was left, so the task was handed to Claude.

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Interactive session Criteria at claim: 72d450b3 92d04e3a 96de3cbe.
- 2026-12-22: Doing -> Done. Kept refused (ADR-0188). Quality gate: 0 failing members. 23 fast tests in other projects fail on this PC only for want of the symbolic link privilege; they pass on Linux.
