---
id: BL-193
title: Port Miller's hashing and system DSL functions into Snip.Miller.Dsl.Functions
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-178, BL-188]
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Hashing, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Hashing, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/System, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/System]
requirement: none
created: 2026-12-17
completed:
---
# BL-193 — Port Miller's hashing and system DSL functions into Snip.Miller.Dsl.Functions

## Goal

Snip.Miller.Dsl.Functions implements Miller's hashing and system functions, each giving mlr 6.24.0's answer: md5 sha1 sha256 sha512 exec hostname next os stat system version.

## Context

Split from BL-174. Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027), so its Go source at tag v6.24.0 (pkg/bifs) may be read and translated; the pinned mlr 6.24.0 binary decides the right answer (ADR-0002): measure before pinning output, with mlr -n put 'end{print ...}'. BCL only. ADR-0075 lays out the parts; values come from Snip.Miller.Records (MillerValue, MillerMap). Register them in the class's registrar file that BL-188 laid down, one file per function or small family inside the folder. Hashing uses System.Security.Cryptography for md5, sha1, sha256, sha512 (the hashing class in 6.24.0 has no crc32). exec, hostname, os, system and version run through the injected system-runner seam; stat reads the file system through an injected seam; measure what next does in a put program; never start a real process in a unit test. Folders Hashing/ and System/.

## Acceptance criteria

- [ ] Every function this task names is registered and callable through the name table with Miller's arity.
- [ ] Each function has unit tests whose expected values were measured with mlr -n put 'end{print ...}' on the pinned binary, including absent and empty inputs and type errors ((error)).
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary passes every gate for the code under Hashing and System.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: da9ea39f fae3d59f 2f18b1f0.
