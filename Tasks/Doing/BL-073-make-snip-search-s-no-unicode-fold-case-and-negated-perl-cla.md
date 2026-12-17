---
id: BL-073
title: Make snip search's --no-unicode fold case and negated Perl classes as ASCII
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-060]
touches: [Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary/ExpressionRewriter.cs, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary/RipgrepMatcher.cs, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests/ExpressionRewriterTests.cs, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests/RipgrepMatcherTests.cs]
requirement: none
created: 2026-12-17
completed:
---
# BL-073 — Make snip search's --no-unicode fold case and negated Perl classes as ASCII

## Goal

`snip search --no-unicode` ignores case only for ASCII letters, and `[\W]`, `[\D]` and `[\S]` inside a class are ASCII, as rg 16.0.0's are.

## Context

BL-060's `ExpressionRewriter` spells `\w`, `\d`, `\s` and `\b` as ASCII but leaves the negated classes inside a class Unicode, and `-i` with `--no-unicode` still folds non-ASCII letters through .NET's IgnoreCase. Measured with rg 16.0.0: `rg --no-unicode -i 'ée'` does not match `Ée` (exit 1).

## Acceptance criteria

- [ ] Unit tests in Snip.Ripgrep.Matcher.UnitTests pin `--no-unicode -i 'ée'` against `Ée` (no match) and a negated Perl class inside a class, each measured with rg 16.0.0.
- [ ] Snip.Ripgrep.Matcher.UnitLibrary meets the quality gates (Measure-CodeQuality.ps1).

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 7451a5dc 28ea341a.
