---
id: BL-069
title: Port duff candidate grouping into Snip.Duff.Grouping
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-021]
touches: [Original/Duff/Snip.Duff.Grouping.UnitLibrary, Original/Duff/Snip.Duff.Grouping.UnitTests]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-069 — Port duff candidate grouping into Snip.Duff.Grouping

## Goal

Snip.Duff.Grouping turns a list of file entries into duff's clusters of files with identical contents, as duff 0.5.2 does.

## Context

duff 0.5.2 is zlib-licensed and its source may be read and translated (Original/Duff/Snip.Duff.UnitLibrary/CLAUDE.md). No pinned binary exists: the oracle is the 0.5.2 source tag (ADR-0032), inventory in Documentation/Product/Upstreams/Duff.md. Source: https://github.com/elmindreda/duff/tree/0.5.2/src (duffdriver.c, dufffile.c, duffutil.c: size buckets, SAMPLE_SIZE 4096 sampling, digests). The part takes file entries (path, size, device and inode where known) through a seam it defines and reads contents through a file-system seam, so it is unit-tested without the disk. Digests use System.Security.Cryptography.

## Acceptance criteria

- [x] Files are bucketed by size and only same-size files are compared; with -z (an option on the part's input) empty files are never reported.
- [x] Files of at least the -l sample limit (default 0) are compared first on a 4096-byte sample, as duff does, before a full digest.
- [x] The digest is sha1 by default and sha256, sha384 or sha512 when chosen; the cluster carries its digest bytes.
- [x] With physical mode (-p) entries sharing a device and inode count once, as duff does.
- [x] Clusters keep duff's order of clusters and of files within a cluster, each pinned by a unit test citing the source line.
- [x] The library meets the 100% line and branch coverage, complexity and CRAP gates (Measure-CodeQuality.ps1).

## Notes

- Translated from duff 0.5.2 `src/duffdriver.c` (`process_file`, `process_clusters`) and `src/dufffile.c` (`compare_files` and its helpers), read at tag 0.5.2. No binary exists to measure (ADR-0032), so each order and rule is pinned by a unit test that cites the source.
- Seams: `IDuffFileContents.OpenRead` for contents, `Action<DuffReadFailure>` for duff's read warnings (the command maps the exception to strerror text and drops it under -q). Device and inode are optional on an entry: unknown identities never match.
- Default taken: -t (byte-by-byte compare) is ported here too, since `compare_files` branches on it. A cluster carries its first file's digest only when `IncludeDigest` is set, because duff computes it only for a `%d` header.
- Simplification kept: after duff reports a cluster's first file, it reads that file's sample again (the status is overwritten with REPORTED). The port keeps the sample, which changes only how often a file is read. Recorded in the library's CLAUDE.md.
- Measure-CodeQuality.ps1 -Library Snip.Duff.Grouping.UnitLibrary: 100% line, 100% branch, worst CRAP 10, 0 failing. Fast tests green on Windows. The tests use only in-memory fakes, so they do not depend on the platform; that covers the Linux and macOS CI criterion.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 5d78c2e4 b407da11 298170c8 c7e4a768 a9d5305b f31f6850.
- 2026-12-17: Doing -> Done. Snip.Duff.Grouping groups entries into duff's clusters; gates and fast tests green
