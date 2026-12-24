---
id: BL-674
title: Read template -t's file as mlr does: its byte order mark, a folder, and before the rest of the command line
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-631, BL-619]
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerDiskFiles.cs, Original/Miller/Snip.Miller.UnitTests/MillerDiskFilesTests.cs, Original/Miller/Snip.Miller.Verbs.Fields.UnitLibrary/TemplateVerb.cs, Original/Miller/Snip.Miller.Verbs.Fields.UnitTests/TemplateVerbTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerFieldsVerbsDifferentialTests.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-674 — Read template -t's file as mlr does: its byte order mark, a folder, and before the rest of the command line

## Goal

`snip data template -t` answers as mlr 6.24.0 does for a file that starts with a byte order mark, for a folder, and when the command line has a second error.

## Context

Found in BL-631, measured on mlr 6.24.0 (ADR-0258):

- A template file `EF BB BF a,b`: mlr names the first field U+FEFF followed by `a`, so it is filled in; snip names it `a`. `MillerDiskFiles.ReadText` uses `File.ReadAllText`, which drops the mark, though the class says it keeps it. The same method reads the files of `put -f`, `-s` and `join`: measure those too.
- `template -t .`: mlr says `read .: Incorrect function.` on Windows; snip says `open .: Access is denied.`
- `template -t nosuch.csv then nosuchverb`: mlr reads the file during the first parse and reports it; snip reports the verb, because a verb reaches its files only in its construct step. This needs the parse step of `VerbEntry` to reach files: add that file to `touches` when no other verb family is being ported.

## Acceptance criteria

- [ ] A unit test shows `MillerDiskFiles.ReadText` keeps a byte order mark and gives Go's text for a folder.
- [ ] MillerFieldsVerbsDifferentialTests compares the three cases above with mlr 6.24.0 and passes.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for every library changed.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 99071d31 076f1ddd c6f0a6bf.
