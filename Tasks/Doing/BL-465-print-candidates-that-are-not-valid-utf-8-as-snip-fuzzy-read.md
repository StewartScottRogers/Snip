---
id: BL-465
title: Print candidates that are not valid UTF-8 as snip fuzzy read them
priority: Low
assignee: Claude
pipeline: feature
depends-on: [BL-163]
touches: [Original/Fzf/Snip.Fzf.UnitLibrary/FzfFilterMode.cs, Original/Fzf/Snip.Fzf.UnitTests/FzfFilterModeTests.cs, Original/Fzf/Snip.Fzf.Filter.UnitLibrary/FzfRecordText.cs, Original/Fzf/Snip.Fzf.Filter.UnitLibrary/FzfFilterItem.cs, Original/Fzf/Snip.Fzf.Filter.UnitLibrary/FzfAnsiCodes.cs, Original/Fzf/Snip.Fzf.Filter.UnitLibrary/CLAUDE.md, Original/Fzf/Snip.Fzf.Filter.UnitTests/FzfRecordTextTests.cs, Conformance/Fzf/Snip.Conformance.Fzf.IntegrationTests/FzfDifferentialTests.cs]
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

- [x] A unit test in Snip.Fzf.UnitTests pins the bytes `FF 3A 62 0A` for that input.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Fzf.UnitLibrary passes every gate.

## Notes

BCL survey: `System.IO.Stream` for the bytes.

- `touches` widened: `FzfFilterItem` in Snip.Fzf.Filter decides which bytes are printed and how a record is decoded, so the host's bytes alone are not enough. No task in Doing held these files.
- Measured on fzf 0.76.0, Windows and Linux alike: fzf prints the record's own bytes only under `--with-nth`. Without it, `printf '\xff:b\n' | fzf -f ''` prints `EF BF BD 3A 62 0A`, with or without `--print0`, `--read0` and `--ansi`; `--accept-nth` prints U+FFFD too, `--with-nth` or not. snip follows fzf (ADR-0002).
- fzf matches and ranks each invalid byte as one U+FFFD: `x E2 82` holds two, where .NET's decoder gives one.
- Held on 2026-12-22 with the code written: Microsoft Defender quarantines Snip.Csvkit.Sqlite.UnitLibrary.dll, so the whole solution cannot be built; Stewart decides. Passed so far: the Filter, command, Session, Finder and Actions unit tests, and the format check of the four changed projects under `Original/Fzf`. Still to run: the whole build, format check and fast suite, `Measure-CodeQuality.ps1` for Snip.Fzf.UnitLibrary and Snip.Fzf.Filter.UnitLibrary, and the new rows of `FzfDifferentialTests`, never yet compiled.

## Log

- 2026-12-21: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 6b620082 a0de1409.
