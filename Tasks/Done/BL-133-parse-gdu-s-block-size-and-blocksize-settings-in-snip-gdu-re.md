---
id: BL-133
title: Parse gdu's BLOCK_SIZE and BLOCKSIZE settings in Snip.Gdu.Report
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-086]
touches: [Original/Gdu/Snip.Gdu.Report.UnitLibrary/Text/BlockSizeSetting.cs, Original/Gdu/Snip.Gdu.Report.UnitTests/Text/BlockSizeSettingTests.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduEnvironment.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduDiskRun.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduAiHelp.cs, Original/Gdu/Snip.Gdu.UnitLibrary/CLAUDE.md, Original/Gdu/Snip.Gdu.UnitTests/GduTestMachine.cs, Original/Gdu/Snip.Gdu.UnitTests/GduDiskRunTests.cs, Original/Gdu/Snip.Gdu.UnitTests/GduEnvironmentTests.cs]
requirement: none
created: 2026-12-17
completed: 2026-12-18
---
# BL-133 — Parse gdu's BLOCK_SIZE and BLOCKSIZE settings in Snip.Gdu.Report

## Goal

snip disk reads BLOCK_SIZE and BLOCKSIZE as gdu 6.0.0 does and counts sizes in blocks.

## Context

gdu's SetBlockSizeFromEnvironment and parseBlockSize (internal/common/ui.go at v6.0.0, MIT): BLOCK_SIZE wins over BLOCKSIZE; human-readable changes nothing, si turns on --si; otherwise an optional count and a unit (k, K, Ki, KiB, kB, M, MB ... E, EB) give the block size, the unit kept as suffix only when no count was given. TextListingOptions.BlockSize and BlockSuffix (BL-086, ADR-0058) take the result; measured with gdu 6.0.0: BLOCK_SIZE=kB gives `        6kB /a` and `      7kB t` on fixture t, BLOCK_SIZE=1000 gives `          6           3 /a` under -npaC. Add a BlockSizeSetting parser here; BL-088 reads the environment at the edge.

## Acceptance criteria

- [x] Unit tests pin each unit, a count with a unit, an invalid value (ignored), human-readable and si.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 70230971 45a3a303.
- 2026-12-18: Measured gdu 6.0.0 (Windows binary; Linux via WSL for an empty BLOCK_SIZE, which blocks the BLOCKSIZE fallback there) and read internal/common/ui.go and internal/stdout/stdout.go at v6.0.0 (MIT). Added BlockSizeSetting (TryParse, ApplyFromEnvironment; gdu reads the variables only when no -k, --no-prefix or --si is in force). BL-088 had left reading the environment to this task, so touches widened to wire it: GduEnvironment.ReadVariable (the environment seam), GduDiskRun applies it, GduAiHelp and the project CLAUDE.md say so; no task in Doing touched those files. Report and Gdu libraries: 100% line and branch, 0 failing members. snip disk and gdu.exe give identical output for BLOCK_SIZE=kB/1000/si/9E, BLOCKSIZE=k and BLOCK_SIZE with -k.
- 2026-12-18: Doing -> Done. snip disk reads BLOCK_SIZE and BLOCKSIZE as gdu 6.0.0 does, measured byte for byte
