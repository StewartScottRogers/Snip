---
id: BL-133
title: Parse gdu's BLOCK_SIZE and BLOCKSIZE settings in Snip.Gdu.Report
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-086]
touches: [Original/Gdu/Snip.Gdu.Report.UnitLibrary/Text/BlockSizeSetting.cs, Original/Gdu/Snip.Gdu.Report.UnitTests/Text/BlockSizeSettingTests.cs]
requirement: none
created: 2026-12-17
completed:
---
# BL-133 — Parse gdu's BLOCK_SIZE and BLOCKSIZE settings in Snip.Gdu.Report

## Goal

snip disk reads BLOCK_SIZE and BLOCKSIZE as gdu 6.0.0 does and counts sizes in blocks.

## Context

gdu's SetBlockSizeFromEnvironment and parseBlockSize (internal/common/ui.go at v6.0.0, MIT): BLOCK_SIZE wins over BLOCKSIZE; human-readable changes nothing, si turns on --si; otherwise an optional count and a unit (k, K, Ki, KiB, kB, M, MB ... E, EB) give the block size, the unit kept as suffix only when no count was given. TextListingOptions.BlockSize and BlockSuffix (BL-086, ADR-0058) take the result; measured with gdu 6.0.0: BLOCK_SIZE=kB gives `        6kB /a` and `      7kB t` on fixture t, BLOCK_SIZE=1000 gives `          6           3 /a` under -npaC. Add a BlockSizeSetting parser here; BL-088 reads the environment at the edge.

## Acceptance criteria

- [ ] Unit tests pin each unit, a count with a unit, an invalid value (ignored), human-readable and si.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 70230971 45a3a303.
