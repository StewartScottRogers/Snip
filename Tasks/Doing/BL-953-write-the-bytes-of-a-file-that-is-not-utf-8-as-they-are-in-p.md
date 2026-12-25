---
id: BL-953
title: Write the bytes of a file that is not UTF-8 as they are in piped snip view
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Bat/Snip.Bat.UnitLibrary, Original/Bat/Snip.Bat.UnitTests, Conformance/Bat]
requirement: none
created: 2026-12-24
completed:
---
# BL-953 — Write the bytes of a file that is not UTF-8 as they are in piped snip view

## Goal

snip view with its output to a pipe or a file writes the input's bytes unchanged, whatever their encoding, as bat 0.27.0 does.

## Context

Measured on 2026-12-24 (BL-772): for a file of the bytes 78 FF FE 0A 79 E9 0A, bat latin.txt, bat -pp latin.txt and bat < latin.txt, all to a pipe, write those bytes, and snip view writes EF BF BD for each of FF, FE and E9, without a message. So snip view a > b damages a Latin-1 text and any binary file. With -n both write U+FFFD, so the decorated printer is right.

SimpleBatPrinter turns PlainLineRenderer's bytes into text for the TextWriter, and BatController.Open reads standard input as text. Snip.Ripgrep reaches the bytes under a StreamWriter or StreamReader (Utf8TextStream, StandardInput); a port cannot reference it (ADR-0004). Keep the order of what is written as text and as bytes, and check the pager and the .NET API, whose writer may hold no stream. BL-773 changes how standard input is read, in the same files.

## Acceptance criteria

- [ ] A unit test pins that a file and standard input with bytes that are not UTF-8 come out unchanged from an undecorated run, one of them after an input that is UTF-8.
- [ ] A differential test compares snip view with the pinned bat for such a file, for such standard input and for -n on such a file.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 657a9ea3 167fd18b 45a3a303.
