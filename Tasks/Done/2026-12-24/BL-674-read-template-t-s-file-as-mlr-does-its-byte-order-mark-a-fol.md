---
id: BL-674
title: Read template -t's file as mlr does: its byte order mark, a folder, and before the rest of the command line
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-631, BL-619]
touches: [Original/Miller/Snip.Miller.UnitLibrary/VerbWiring, Original/Miller/Snip.Miller.UnitLibrary/MillerRun.cs, Original/Miller/Snip.Miller.UnitLibrary/GoReadErrorStream.cs, Original/Miller/Snip.Miller.UnitTests/GoReadErrorStreamTests.cs, Original/Miller/Snip.Miller.UnitTests/FakeMillerFiles.cs, Original/Miller/Snip.Miller.UnitTests/MillerInPlaceRunTests.cs, Original/Miller/Snip.Miller.UnitTests/VerbWiring/FamilyVerbAdapterTests.cs, Original/Miller/Snip.Miller.Verbs.Contracts.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Contracts.UnitTests/VerbTestRun.cs, Original/Miller/Snip.Miller.Verbs.Fields.UnitLibrary/TemplateFileHeader.cs, Original/Miller/Snip.Miller.Verbs.Fields.UnitTests/TemplateFileHeaderTests.cs, Original/Miller/Snip.Miller.Verbs.Output.UnitTests/TeeVerbTests.cs, Documentation/Planning/Decisions/ADR-0258-miller-s-field-verbs-carry-go-s-case-tables-and-share-reshape-s-sort-sources.md, Original/Miller/Snip.Miller.UnitLibrary/MillerDiskFiles.cs, Original/Miller/Snip.Miller.UnitTests/MillerDiskFilesTests.cs, Original/Miller/Snip.Miller.Verbs.Fields.UnitLibrary/TemplateVerb.cs, Original/Miller/Snip.Miller.Verbs.Fields.UnitTests/TemplateVerbTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerFieldsVerbsDifferentialTests.cs, Original/Miller/Snip.Miller.UnitLibrary/IMillerFiles.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerFileRead.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerRcLoader.cs, Original/Miller/Snip.Miller.Options.UnitTests/MillerRcLoaderTests.cs, Original/Miller/Snip.Miller.Options.UnitTests/MillerSeamRecordTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Documentation/Planning/Decisions/ADR-0368-snip-data-reads-whole-files-as-bytes-in-utf-8-and-template-refuses-a-name-it-would-change.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-23
completed: 2026-12-24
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

- [x] A unit test shows `MillerDiskFiles.ReadText` keeps a byte order mark and gives Go's text for a folder.
- [x] MillerFieldsVerbsDifferentialTests compares the three cases above with mlr 6.24.0 and passes.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for every library changed.

## Notes

- 2026-12-24: the third case was first set aside because BL-661 held its files, and done here once BL-661 had landed: `VerbEntry.Parse` can open a file, so `IMillerVerb.Scan` and every adapter in `VerbWiring` get the files. The BL-853 named in the Log was never pushed; that ID is another task now.
- `touches` widened: `.mlrrc` that is a folder must stop the run (`MillerFileRead`, `MillerRcLoader`), and the decision is ADR-0368.
- `put -f` of a program file or folder that may not be read ended with an unhandled exception; it now gives mlr's error.
- mlr's `join -f` of a folder does not end (stopped after 20 seconds, Windows and Linux); snip reports the folder and exits 1. Left so.

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 99071d31 076f1ddd c6f0a6bf.
- 2026-12-24: Doing -> Backlog. To correct its criteria: the third case needs files BL-661 is changing and is now BL-853.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 99071d31 d8b16794 c6f0a6bf.
- 2026-12-24: Doing -> Backlog. To restore its criteria: BL-661 is done, so the third case is done here after all.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 99071d31 076f1ddd c6f0a6bf.
- 2026-12-24: Doing -> Done. template -t and the other whole files snip data reads answer as mlr 6.24.0 does. Miller differential suite: Windows 2429 passed, 0 failed, 31 skipped; Linux 2449 passed, 2 failed (BL-811), 9 skipped. ADR-0368.
