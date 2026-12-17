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
completed: 2026-12-17
---
# BL-073 — Make snip search's --no-unicode fold case and negated Perl classes as ASCII

## Goal

`snip search --no-unicode` ignores case only for ASCII letters, and `[\W]`, `[\D]` and `[\S]` inside a class are ASCII, as rg 16.0.0's are.

## Context

BL-060's `ExpressionRewriter` spells `\w`, `\d`, `\s` and `\b` as ASCII but leaves the negated classes inside a class Unicode, and `-i` with `--no-unicode` still folds non-ASCII letters through .NET's IgnoreCase. Measured with rg 16.0.0: `rg --no-unicode -i 'ée'` does not match `Ée` (exit 1).

## Acceptance criteria

- [x] Unit tests in Snip.Ripgrep.Matcher.UnitTests pin `--no-unicode -i 'ée'` against `Ée` (no match) and a negated Perl class inside a class, each measured with rg 16.0.0.
- [x] Snip.Ripgrep.Matcher.UnitLibrary meets the quality gates (Measure-CodeQuality.ps1).

## Notes

- Measured with rg 16.0.0 (`--no-unicode -i`): `ée` does not match `Ée` but matches `éE`; `ÉE` matches `Ée`; `[\W]` matches `é` and space, not `K`/`9`; `[^\W]` matches `K`, not `é`; `[\D]` matches `é` not `9`; `[\S]` matches `é` not space; `k`/`S` do not match the Kelvin sign/long s; `\W` matches the Kelvin sign.
- Decision (ADR-0077): keep `RegexOptions.IgnoreCase` and rewrite under `--no-unicode`: non-ASCII atoms outside a class get `(?-i:...)`; `k`/`s`, `\w` and `\W` outside a class treat U+017F and U+212A exactly; `[\W]`, `[\D]`, `[\S]` become explicit ranges.
- Known remaining difference (ADR-0077): inside a class naming ASCII `s`/`k` or `[\W]`, the long s and Kelvin sign still differ from rg under `-i`. Filed BL-167 for rg's "Unicode not allowed here" refusal of a non-ASCII literal inside a class.
- Platform-neutral: pure regex unit tests, no file system.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 7451a5dc 28ea341a.
- 2026-12-17: Doing -> Done. snip search --no-unicode folds case for ASCII letters only and reads negated Perl classes inside a class as ASCII
