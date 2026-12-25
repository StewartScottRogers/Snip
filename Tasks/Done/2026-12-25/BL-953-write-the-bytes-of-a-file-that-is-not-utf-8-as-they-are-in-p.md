---
id: BL-953
title: Write the bytes of a file that is not UTF-8 as they are in piped snip view
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Bat/Snip.Bat.UnitLibrary, Original/Bat/Snip.Bat.UnitTests, Conformance/Bat, Documentation/Product/Upstreams/Bat.md, Documentation/Planning/Decisions, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-953 — Write the bytes of a file that is not UTF-8 as they are in piped snip view

## Goal

snip view with its output to a pipe or a file writes the input's bytes unchanged, whatever their encoding, as bat 0.27.0 does.

## Context

Measured on 2026-12-24 (BL-772): for a file of the bytes 78 FF FE 0A 79 E9 0A, bat latin.txt, bat -pp latin.txt and bat < latin.txt, all to a pipe, write those bytes, and snip view writes EF BF BD for each of FF, FE and E9, without a message. So snip view a > b damages a Latin-1 text and any binary file. With -n both write U+FFFD, so the decorated printer is right.

SimpleBatPrinter turns PlainLineRenderer's bytes into text for the TextWriter, and BatController.Open reads standard input as text. Snip.Ripgrep reaches the bytes under a StreamWriter or StreamReader (Utf8TextStream, StandardInput); a port cannot reference it (ADR-0004). Keep the order of what is written as text and as bytes, and check the pager and the .NET API, whose writer may hold no stream. BL-773 changes how standard input is read, in the same files.

## Acceptance criteria

- [x] A unit test pins that a file and standard input with bytes that are not UTF-8 come out unchanged from an undecorated run, one of them after an input that is UTF-8.
- [x] A differential test compares snip view with the pinned bat for such a file, for such standard input and for -n on such a file.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- Touches widened by Bat.md (the measurements), ADR-0426 with its index row, and KnownDifferences.txt; no task in Doing names them.
- Measured on 2026-12-24 on Windows: 152 command lines over 20 contents (Latin-1, NUL, lone CR, no last line feed, half characters, UTF-8, UTF-16 and UTF-32 marks, 300 KB of every byte) from files, standard input and both. 108 differed or used a reserved file name before; all 152 match now.
- Fixed on the spot: a pager was given damaged bytes, and what it wrote to a pipe or file was damaged again (`SystemPagerProcesses`).
- The .NET API and the MCP server give text, with U+FFFD for bytes that are not UTF-8 (ADR-0426).
- For BL-773: `StandardStreamBytes.ReadToEnd` is the one place that reads standard input.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 657a9ea3 167fd18b 45a3a303.
- 2026-12-24: Doing -> Done. Piped snip view writes the bytes of files, standard input and pagers unchanged, whatever their encoding, as bat 0.27.0 does.
