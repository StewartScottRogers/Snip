---
id: AF-0030
title: snip data copies the rest of the line at every quote in a CSV quoted field, so reading is quadratic and hangs
auditor: security
severity: High
status: accepted
reason: A defect to fix (Snippy Cookbook Author)
key: security:Original/Miller/Snip.Miller.Formats.UnitLibrary/Csv/CsvFieldReader.cs:AfterClosingQuote:resource-blowup
reproduction: none
task: BL-1097
tasks: BL-1097
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0030 - snip data copies the rest of the line at every quote in a CSV quoted field, so reading is quadratic and hangs

## Summary

High finding from the security auditor at `Original/Miller/Snip.Miller.Formats.UnitLibrary/Csv/CsvFieldReader.cs:203`: snip data copies the rest of the line at every quote in a CSV quoted field, so reading is quadratic and hangs.

## Evidence

Location: `Original/Miller/Snip.Miller.Formats.UnitLibrary/Csv/CsvFieldReader.cs:203`

AfterClosingQuote does `string rest = this.current[this.at..];` for each quote met inside a quoted field. `--icsv --ojson cat` on a header plus one line of N quotes took 2.3 s at N=100,000, 10.6 s at N=400,000 and 40.8 s at N=900,000. mlr 6.24.0 took about 0.2 s each time, all ending with the same error. With 10,000,000 quotes snip was killed at 60 s and mlr ended in 0.4 s.

## Reproduction

Run from the repository root:

```powershell
[IO.File]::WriteAllText("$env:TEMP\q.csv", "a,b`n" + ('"' * 900000) + "`n"); Measure-Command { dotnet run --project Hosts/Snip/Snip.Console -c Release -p:PublishAot=false -- data --icsv --ojson cat "$env:TEMP\q.csv" }
```

- Expected: About as fast as mlr: well under 2 s, ending `mlr: CSV header/data length mismatch`.
- Actual: About 41 s, against 0.22 s for mlr 6.24.0.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> accepted. A defect to fix. Decided by the Snippy Cookbook Author.
