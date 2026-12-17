---
id: BL-234
title: Pin every Miller main flag section against mlr 6.24.0 in Snip.Miller.Options
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-178, BL-233]
touches: [Original/Miller/Snip.Miller.Options.UnitLibrary/MillerColorFlags.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerColorNames.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerFileFormatFlags.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerFormatOnlyFlags.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerInputHandlingFlags.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerKeystrokeSaverFlags.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerLegacyFlags.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerMiscFlags.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerSeparatorFlags.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerSeparatorNames.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerFlagTable.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerFlagBuilder.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerFlagInput.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerFlagResult.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerFlag.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerIntegerText.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerShortFlagSplitter.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerReaderOptions.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerWriterOptions.cs, Original/Miller/Snip.Miller.Options.UnitTests/MillerFlagTableTests.cs, Original/Miller/Snip.Miller.Options.UnitTests/MillerColorNamesTests.cs, Original/Miller/Snip.Miller.Options.UnitTests/MillerIntegerTextTests.cs, Original/Miller/Snip.Miller.Options.UnitTests/MillerShortFlagSplitterTests.cs]
requirement: none
created: 2026-12-17
completed:
---
# BL-234 — Pin every Miller main flag section against mlr 6.24.0 in Snip.Miller.Options

## Goal

Every main flag in Miller.md's Options table parses as mlr 6.24.0 does, with its aliases and value syntax.

## Context

Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027), so its Go source at tag v6.24.0 (pkg/cli, pkg/climain) may be read and translated; the pinned mlr 6.24.0 binary decides the right answer (ADR-0002): measure before pinning output. BCL only. ADR-0075 lays out the parts. Start from the flag table files committed by BL-233 in Snip.Miller.Options. Miller.md's Options table lists every flag by section with its aliases, including the --X2Y keystroke-savers, -p, -T and the legacy no-op flags. Compare each section with the pinned binary and fix what differs.

## Acceptance criteria

- [ ] Every flag in Miller.md's Options table is recognised with its aliases and value syntax, each section pinned by unit tests against mlr 6.24.0's behaviour.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Options.UnitLibrary passes every gate.

## Notes

Split from BL-167.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 50bf9dc9 8bc57e7a.
