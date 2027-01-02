---
id: AF-0016
title: FindOutputFile_StreamWriter_AsksTheProcess asserts nothing
auditor: quality
severity: Low
status: proposed
reason:
key: quality:Original/Ripgrep/Snip.Ripgrep.UnitTests/RipgrepEnvironmentTests.cs:FindOutputFile_StreamWriter_AsksTheProcess:no-assertion
reproduction: none
task: none
tasks:
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0016 - FindOutputFile_StreamWriter_AsksTheProcess asserts nothing

## Summary

Low finding from the quality auditor at `Original/Ripgrep/Snip.Ripgrep.UnitTests/RipgrepEnvironmentTests.cs:28`: FindOutputFile_StreamWriter_AsksTheProcess asserts nothing.

## Evidence

Location: `Original/Ripgrep/Snip.Ripgrep.UnitTests/RipgrepEnvironmentTests.cs:28`

The body calls FindOutputFile and discards the answer: _ = RipgrepEnvironment.ForThisMachine().FindOutputFile(...). The comment says 'only that it is asked for is pinned', but nothing checks that either, so an implementation that returned null without asking would pass. IsReadable_StreamReader_AsksTheProcess in the same file shows the testable form, with the question passed in as a delegate.

## Reproduction

Run from the repository root:

```powershell
Select-String -Path Original/Ripgrep/Snip.Ripgrep.UnitTests/RipgrepEnvironmentTests.cs -Pattern 'FindOutputFile_StreamWriter_AsksTheProcess' -Context 0,7
```

- Expected: The test asserts that the process was asked.
- Actual: The result is assigned to _ and the body holds no assertion.

## Re-audits

## Log

- 2027-01-02: filed proposed.
