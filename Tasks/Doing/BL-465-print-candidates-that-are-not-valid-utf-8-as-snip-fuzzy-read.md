---
id: BL-465
title: Print candidates that are not valid UTF-8 as snip fuzzy read them
priority: Low
assignee: Claude
pipeline: feature
depends-on: [BL-163]
touches: [Original/Fzf/Snip.Fzf.UnitLibrary/FzfFilterMode.cs, Original/Fzf/Snip.Fzf.UnitTests/FzfFilterModeTests.cs]
requirement: none
created: 2026-12-21
completed:
---
# BL-465 — Print candidates that are not valid UTF-8 as snip fuzzy read them

## Goal

snip fuzzy -f prints a candidate holding bytes that are not valid UTF-8 as it was read, as fzf 0.76.0 does.

## Context

Found by BL-163. Measured on 2026-12-21: `printf '\xff:b\n' | fzf -f ''` with `-d : --with-nth={1}x` prints the bytes `FF 3A 62 0A`; snip prints `EF BF BD 3A 62 0A`. `FzfFilterItem` keeps the record's bytes, but `FzfFilterMode.RunAsync` reads `SnipInvocation.Input`, a `TextReader` that has already decoded them, and writes text. With `--accept-nth={1}x` fzf itself prints `EF BF BD 78 0A`, as snip does. See how the other ports pass bytes through a host before choosing a way; if it needs a change to Snip.Command.Abstractions, file that as its own task and depend on it.

## Acceptance criteria

- [ ] A unit test in Snip.Fzf.UnitTests pins the bytes `FF 3A 62 0A` for that input.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Fzf.UnitLibrary passes every gate.

## Notes

BCL survey: `System.IO.Stream` for the bytes.

## Log

- 2026-12-21: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 6b620082 a0de1409.
