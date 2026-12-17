---
id: BL-062
title: Port ripgrep's --pre, --pre-glob and --search-zip into Snip.Ripgrep.Searcher
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-061]
touches: [Original/Ripgrep/Snip.Ripgrep.Searcher.UnitLibrary/Preprocessing, Original/Ripgrep/Snip.Ripgrep.Searcher.UnitTests/Preprocessing]
requirement: none
created: 2026-12-17
completed:
---
# BL-062 — Port ripgrep's --pre, --pre-glob and --search-zip into Snip.Ripgrep.Searcher

## Goal

Snip.Ripgrep.Searcher runs --pre commands (filtered by --pre-glob) and -z decompressors as child processes and searches their output, as rg 16.0.0 does.

## Context

--help in Documentation/Product/Upstreams/Ripgrep.md: -z supports gzip, bzip2, xz, LZ4, LZMA, Brotli and Zstd files through binaries on PATH, and a missing binary is reported only under --debug. Child processes go behind a process seam for unit tests; real ones only in an IntegrationTests project. ripgrep source: crates/cli/src/decompress.rs (MIT).

## Acceptance criteria

- [ ] Unit tests through a process seam cover --pre, --pre-glob (including `!` exclusion) and -z choosing the decompressor by file extension.
- [ ] A missing decompressor or --pre command gives rg 16.0.0's message and exit code, measured and pinned in a unit test.
- [ ] The library meets the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30 (Measure-CodeQuality.ps1).

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 9cc99501 11b705c5 5970ef41.
