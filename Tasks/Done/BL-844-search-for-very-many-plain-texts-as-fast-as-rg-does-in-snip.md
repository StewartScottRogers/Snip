---
id: BL-844
title: Search for very many plain texts as fast as rg does in snip search
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-485]
touches: [Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests, Original/Ripgrep/Snip.Ripgrep.UnitLibrary/MatcherBuilder.cs, Original/Ripgrep/Snip.Ripgrep.UnitLibrary/RipgrepRun.cs, Original/Ripgrep/Snip.Ripgrep.UnitTests/RipgrepCommandTests.cs, Documentation/Planning/Decisions/ADR-0456-snip-search-looks-for-a-long-list-of-plain-texts-with-an-automaton-read-backward.md]
requirement: none
created: 2026-12-23
completed: 2026-12-26
---
# BL-844 — Search for very many plain texts as fast as rg does in snip search

## Goal

`snip search -F -f` with a million words takes seconds and not a minute.

## Context

Found in BL-485. Each line of the file becomes one choice in a single .NET expression. On a computer busy with other work, a file of 100,000 words took
about 10 s with 220 MB, and one of 1,000,000 words 60 s with 1.4 GB; rg 16.0.0 took 4 s for the million. rg takes such a list whatever
`--regex-size-limit` says, so `snip search` does too (ADR-0352). `SearchValues<string>` in the base class library may do for the case-sensitive case
without `-w` and `-x`, but rg reports the first text of the list that matches at a position, not the longest: measure before choosing.

## Acceptance criteria

- [x] A file of 1,000,000 different words with `-F -f` is searched in at most a quarter of the time and memory taken before, both measured and written under Notes.
- [x] The matches are those of the single expression, in a unit test with texts that start with one another.
- [x] The changed libraries meet the quality gates (Measure-CodeQuality.ps1).

## Notes
- From 1,000 plain texts on, without -w, -x, -P or --no-unicode, an Aho-Corasick automaton read backward searches them (ADR-0456).
- Measured with Release builds on a computer at full load, `-c -F -f` with 1,000,000 words over 20 lines: before, stopped after more than 580 CPU seconds at a peak of
  986 MB and still not done; after, 6.4 s (6.0 CPU seconds) and 246 MB; rg 16.0.0 14.4 s and 587 MB. So at most a quarter of both.
- A short list takes the expression as before. With -w, -x or a real expression among them, a long list takes as long as before.
- Hostile input (very long, very many and overlapping texts, cancellation) is covered by unit tests with time limits.
- With -i the million words are refused for --regex-size-limit, as rg refuses them.
- The new build's output equals the old one's for 27 options over two lists; what differs from rg there is the empty match beside a byte that is not UTF-8 (BL-755, KnownDifferences.txt).
- Found: 0 tasks, 0 fixes beyond the task, 0 new lines in KnownDifferences.txt.

## Log

- 2026-12-23: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: 936cee71 9a3a997f db405df1.
- 2026-12-26: Doing -> Backlog. Stopped just after the claim because the session restarts. No work was done.
- 2026-12-26: Backlog -> Doing. Criteria at claim: 936cee71 9a3a997f db405df1.
- 2026-12-26: Doing -> Done. A long list of plain texts is searched with an automaton (ADR-0456).
