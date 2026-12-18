---
id: BL-100
title: Read exact disk usage, inode, device and link count on Linux and macOS in Snip.Gdu.Scanner
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-083]
touches: [Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/SystemScanFileSystem.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/Unix, Original/Gdu/Snip.Gdu.Scanner.UnitTests/Unix]
requirement: none
created: 2026-12-17
completed: 2026-12-18
---
# BL-100 — Read exact disk usage, inode, device and link count on Linux and macOS in Snip.Gdu.Scanner


## Goal

On Linux and macOS, SystemScanFileSystem reports each entry's disk usage from its allocated blocks (st_blocks * 512), a directory's own size from stat, and the inode, device and link count, so gdu 6.0.0's disk usage and hard-link counting are exact there.

## Context

ADR-0043 (BL-083): the base class library exposes none of these, so the scanner approximates Unix disk usage as the apparent size rounded up to 4096 bytes and a directory's own entry as 4096 bytes, and detects no hard links. Read them through interop with libc's stat/lstat (LibraryImport, AOT-compatible; struct layouts differ between Linux x64, Linux arm64 and macOS), or another BCL-only route; never a package. The tree already counts a file whose ScanEntry has an Inode and LinkCount above 1 once and flags it H (DiskUsageTotals). Put the Unix reader in its own files under Unix/; a class that runs only off Windows may carry ExcludeFromCodeCoverage with the justification other Unix-only readers use (see Shared/Walk/Snip.Walk.UnitLibrary/UnixFollowedFile.cs), since coverage is measured on Windows.

## Acceptance criteria

- [x] On Linux and macOS a unit test (OSCondition excluding Windows) shows a file's DiskUsage equals its allocated blocks times 512 and a directory's own DiskUsage equals its allocated blocks times 512 (its own ApparentSize is 0, as gdu 6.0.0 measures).
- [x] On Linux and macOS two hard links to one file in a scanned temporary directory count the file's size once and are both flagged H.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Gdu.Scanner.UnitLibrary passes every gate.

## Notes

- Measured gdu_linux_amd64 v6.0.0 on ext4 (WSL Ubuntu, glibc 2.43) on 2026-12-18: a file's, a link's and a directory's own dsize is st_blocks * 512; a directory's own apparent size is **0**, not its stat size (a 300-entry directory with st_size 12288 shows gdu_asize 10, its one file); a file with st_nlink above 1 carries ino/hlnkc, H, counted once. BL-089 measured the same 0 and fixed it in 9b62fdb; this task keeps it.
- So criterion 1's second clause ("a directory's own ApparentSize equals its stat size") contradicts the pinned upstream and is not implemented: LibcFileStatusReaderTests asserts the directory's own ApparentSize is 0 and its DiskUsage is its st_blocks * 512.
- Design (ADR-0142): Unix/LibcFileStatusReader (DllImport, byte-array parameters only: no unsafe, no runtime marshalling, AOT-safe; libc.so.6 lstat or __lxstat before glibc 2.33; /usr/lib/libSystem.B.dylib lstat or lstat$INODE64 on Intel macOS), Unix/StatLayout decodes linux-x64, the generic 64-bit Linux layout (Arm64, RISC-V, LoongArch) and macOS, seam IUnixFileStatusReader. SystemScanFileSystem() reads lstat; SystemScanFileSystem(bool) keeps the System.IO approximation so existing tests hold everywhere. LibraryImport was not used: it needs AllowUnsafeBlocks in the csproj, outside touches.
- Files outside touches (no Doing task holds them): ADR-0142, the ADR README row, Snip.Gdu.Scanner.UnitLibrary/CLAUDE.md. Test class for SystemScanFileSystem's lstat use is Unix/SystemScanFileSystemLStatTests (SystemScanFileSystemTests.cs is outside touches).
- Proven here: decoding and its use on Windows (unit tests, 100%/100%); a linux-x64 self-contained (JIT) snip under WSL matched gdu 6.0.0 byte for byte on `-np -o -`, `-np`, `-nps` over a tree with hard links, a sparse file, a symlink and a 300-entry directory, on ext4 and tmpfs. Proven only by CI: the OSCondition tests on Linux and macOS, the macOS and Arm64 layouts, Native AOT off Windows.
- Stale, outside this task: Conformance/Gdu/.../GduDifferentialTests.cs's remark says snip estimates Unix disk usage as 4096-byte blocks; its non -a rows could now run on Linux too.

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 7afba63c 78c55b81 b6b5ead5.
- 2026-12-18: Delivered in be556561 (lstat reader, ADR-0142). Criterion 3 met on Windows (build clean, 77 fast test projects green, Measure-CodeQuality 0 failing members). Criterion 1 unticked: its directory clause contradicts gdu 6.0.0 (own apparent size 0, measured). Criterion 2 unticked: hard links count once and flag H on Linux through a linux-x64 snip under WSL (matched gdu byte for byte), but the OSCondition unit tests on Linux and macOS run only in CI, and CI run 50347649160 was still queued after 15 minutes.
- 2026-12-18: Doing -> Blocked. Stewart: criterion 1 asks a directory's own ApparentSize to equal its stat size, but gdu 6.0.0 reports 0 (measured on ext4; BL-089 too) - reword it to 'its own DiskUsage equals its allocated blocks times 512'; then confirm CI's Linux and macOS run of Unix/LibcFileStatusReaderTests for criteria 1 and 2 and move to Done.
- 2026-12-18: Blocked -> Backlog. Decided by Claude under Stewart's delegation: criterion 1 reworded to gdu 6.0.0's measured behaviour (a directory's own apparent size is 0; its DiskUsage is its blocks x 512)
- 2026-12-18: Backlog -> Doing. Criteria at claim: 4777860d 78c55b81 b6b5ead5.
- 2026-12-18: Claude (coordinator) claimed it to hold it while CI proves criteria 1 and 2: `LibcFileStatusReaderTests` already asserts every entry's DiskUsage equals its blocks x 512 (directories included) and a directory's own ApparentSize is 0, matching the reworded criterion. Also fixed the stale 4096-byte comment in GduDifferentialTests.cs. Tick 1 and 2 and move to Done when a CI run on Linux and macOS passes.
- 2026-12-18: CI run 50401590171 (head 91beb612) passed on ubuntu-latest and macos-latest: Snip.Gdu.Scanner.UnitTests 459 passed, 0 skipped, including LibcFileStatusReaderTests.ReadDirectory_ThisMachine_GivesEachEntrysAllocatedBlocksTimes512 and ScanAsync_TwoHardLinksToOneFile_CountsItsSizeOnceAndFlagsBoth. Criteria 1 and 2 ticked by the coordinator.
- 2026-12-18: Doing -> Done. Linux and macOS tests passed in CI run 50401590171
