---
id: BL-1097
title: Fix AF-0030: snip data copies the rest of the line at every quote in a CSV quoted field, so reading is quadratic and hangs
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Miller/Snip.Miller.Formats.UnitLibrary/Csv/CsvFieldReader.cs]
requirement: none
created: 2027-01-02
completed:
---
# BL-1097 — Fix AF-0030: snip data copies the rest of the line at every quote in a CSV quoted field, so reading is quadratic and hangs

## Goal

The defect the audit office reported as AF-0030 is fixed: its reproduction no longer reproduces, so a re-audit can close the finding.

## Context

Filed from audit finding AF-0030 (High, security auditor), which Stewart accepted. The finding's file is on the audit office's paths, which a dark factory lane may not read or run; everything this task needs is below.

Location: `Original/Miller/Snip.Miller.Formats.UnitLibrary/Csv/CsvFieldReader.cs:203`

Location: `Original/Miller/Snip.Miller.Formats.UnitLibrary/Csv/CsvFieldReader.cs:203`

AfterClosingQuote does `string rest = this.current[this.at..];` for each quote met inside a quoted field. `--icsv --ojson cat` on a header plus one line of N quotes took 2.3 s at N=100,000, 10.6 s at N=400,000 and 40.8 s at N=900,000. mlr 6.24.0 took about 0.2 s each time, all ending with the same error. With 10,000,000 quotes snip was killed at 60 s and mlr ended in 0.4 s.

Reproduction, from the finding:

Run from the repository root:

```powershell
[IO.File]::WriteAllText("$env:TEMP\q.csv", "a,b`n" + ('"' * 900000) + "`n"); Measure-Command { dotnet run --project Hosts/Snip/Snip.Console -c Release -p:PublishAot=false -- data --icsv --ojson cat "$env:TEMP\q.csv" }
```

- Expected: About as fast as mlr: well under 2 s, ending `mlr: CSV header/data length mismatch`.
- Actual: About 41 s, against 0.22 s for mlr 6.24.0.

The finding closes only when a later re-audit by the security auditor confirms the fix, never because this task reaches Done.

## Acceptance criteria

- [ ] The finding's reproduction, run from the repository root, gives the expected result, not the actual one it recorded.
- [ ] `dotnet build` and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) pass.

## Notes

## Log

- 2027-01-02: Created.
