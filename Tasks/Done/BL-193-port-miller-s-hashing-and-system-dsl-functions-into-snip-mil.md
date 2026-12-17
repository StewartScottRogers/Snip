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
completed: 2026-12-17
---
# BL-193 — Port Miller's hashing and system DSL functions into Snip.Miller.Dsl.Functions

## Goal

Snip.Miller.Dsl.Functions implements Miller's hashing and system functions, each giving mlr 6.24.0's answer: md5 sha1 sha256 sha512 exec hostname next os stat system version.

## Context

Split from BL-174. Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027), so its Go source at tag v6.24.0 (pkg/bifs) may be read and translated; the pinned mlr 6.24.0 binary decides the right answer (ADR-0002): measure before pinning output, with mlr -n put 'end{print ...}'. BCL only. ADR-0075 lays out the parts; values come from Snip.Miller.Records (MillerValue, MillerMap). Register them in the class's registrar file that BL-188 laid down, one file per function or small family inside the folder. Hashing uses System.Security.Cryptography for md5, sha1, sha256, sha512 (the hashing class in 6.24.0 has no crc32). exec, hostname, os, system and version run through the injected system-runner seam; stat reads the file system through an injected seam; measure what next does in a put program; never start a real process in a unit test. Folders Hashing/ and System/.

## Acceptance criteria

- [x] Every function this task names is registered and callable through the name table with Miller's arity.
- [x] Each function has unit tests whose expected values were measured with mlr -n put 'end{print ...}' on the pinned binary, including absent and empty inputs and type errors ((error)).
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary passes every gate for the code under Hashing and System.

## Notes

- Ported from Miller v6.24.0 `pkg/bifs/hashing.go` and `system.go` (BSD-2-Clause). Hashing/DigestFunctions.cs (md5 sha1 sha256 sha512 via System.Security.Cryptography, lowercase hex of UTF-8 bytes); System/SystemInformationFunctions.cs (hostname os version next), ShellFunction.cs (system), ExecFunction.cs (exec), StatFunction.cs (stat); both registrars wire them.
- Measured on the pinned mlr 6.24.0 (`mlr -n put 'end{print ...}'`): only string or empty hashes (an int from data is (error)); system trims trailing newlines, gives empty for no output and (error) on failure; stat's mode prints as Go octal (`0666`, directory `020000000777` = 2147484159); next() is (error) in put (end block and per record); exec() with no arguments is (error), a non-array second argument passes no arguments, a non-array `env` empties the environment.
- Decided (ADR-0097): stat adds Go's ModeDir bit itself from IsDirectory; where Go panics in exec (options not a map, combined_output not a boolean) and where exec gets a map or array for text, snip gives (error). Tests use scripted seams (System/ScriptedSystemRunner.cs, ScriptedFileStatusReader.cs); no test starts a process or reads the disk, so they are platform-neutral.
- Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary: 100% line, 100% branch, worst CRAP 10, 0 failing members. Full build clean, fast tests green.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: da9ea39f fae3d59f 2f18b1f0.
- 2026-12-17: Doing -> Done. Miller's md5 sha1 sha256 sha512 exec hostname next os stat system version DSL functions give mlr 6.24.0's answers
