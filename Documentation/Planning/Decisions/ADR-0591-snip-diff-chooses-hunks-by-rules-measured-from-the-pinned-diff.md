# ADR-0591 — snip diff chooses hunks by rules measured from the pinned diff

- **Status:** Accepted
- **Date:** 2026-12-30
- **Decided by:** Claude under Stewart's delegation

## Context

`snip diff` must write GNU diff 3.12's bytes, and diffutils' source is never opened (ADR-0590). Many edits can be shown in
more than one way, so the bytes depend on how diff chooses. This records the choices `snip diff` makes and how each was found.

## How the rules were found

The comparison is E. W. Myers' published linear-space algorithm ("An O(ND) Difference Algorithm and Its Variations", 1986).
What it leaves open was settled by running the pinned binary on made-up and random files and changing Snip until the two
agreed. Claude's general knowledge of how diff programs are commonly built (leaving out lines before the search, limiting its
cost, sliding runs) suggested what to probe for; no source of diffutils was read, and every number below was fitted to what
the binary printed.

## Which lines are shown

1. **Common ends are set aside.** The lines both files begin with and end with are not compared, except as many as are shown
   as context (none in the normal format). A run cannot move further into them, so `-u` may place a change differently
   from the normal format.
2. **Lines are left out of the search** and marked changed when the other file does not have them. A line it has more than
   *many* times is left out too when it lies well inside a stretch of such lines: *many* is 5, doubled for each time the
   file's length divided by 64 can be quartered. In a stretch, which begins and ends with a line the other file lacks: if
   more than a quarter are frequent, all are searched; a block of frequent lines of at least the smallest block (1 doubled
   for each time the stretch's length divided by 4 can be quartered, plus 1) is searched; and from each end, frequent lines
   are searched until 3 lines the other file lacks stand together, or one is met 8 or more lines in. `LeftOutLines`.
   Under `-d` no line is left out, not even one the other file lacks: leaving those out kept a different one of two equal
   lines in about one in five small random pairs (measured 2026-12-31, BL-1037; none of 624 pairs differed after).
3. **The search** takes diagonals from the highest down, going forwards and then backwards. After 4096 steps without meeting
   (more for very large files: four times the square root of the lines compared, both files' together, counted before any
   is left out; `-d` has no limit) it splits at the point that has covered
   most; where the two directions have covered as much, at the backward one.
4. **Runs slide** as far down as equal lines allow, merging with the runs they meet, unless a place higher up puts a run of
   one file beside a run of the other (ADR-0590).

Measured on 2026-12-30 with the Windows x64 binary: the normal format of over 15,000 generated pairs (up to 485,000 lines
together, among them files with repeated lines inside rewritten blocks) and the whole output of 1,200 pairs with `-U0` to
`-U5` and missing final newlines, no difference. A differential test keeps a sample of each.

## What differs by platform

Following the pinned binaries: an unknown, ambiguous or incomplete option is worded as MSYS words it on Windows and as glibc
words it elsewhere; a file is binary when a NUL byte is in its first 65,536 bytes on Windows and its first 4,096 elsewhere.

## Other choices

- Messages name the program `diff`, as GNU diff does when a shell finds it on its search path.
- Names are quoted for the locale of `LC_ALL`, `LC_CTYPE` or `LANG`; times follow `TZ`. Neither sets an option, so the MCP
  server reads them too (ADR-0440).
- `-` is standard input; a directory beside a file means the file of that name in it; on Windows `/dev/null` and `nul`
  are empty.
- A text file of more than 1 GiB or 50 million lines ends with `diff: memory exhausted` and exit code 2, so that an endless
  input cannot take all memory. Binary files are compared block by block, whatever their size.
- Ported: `--normal`, `-u`, `-U`, `--unified`, `--`. Every other option of GNU diff, and comparing two directories, ends with
  exit code 2 and says it is not yet ported (BL-1030). *Superseded:* ADR-0592 to ADR-0596 ported more;
  `Original/Diff/SCOPE.md` says what is taken now.
- The libraries are `Snip.Diff.UnitLibrary` and `Snip.Diff.Comparison.UnitLibrary`.
- CI does not compare `snip diff` with GNU diff: the workflow that installs the pinned binaries downloads only programs
  Stewart has approved (ADR-0015, ADR-0590). *Superseded:* the Integration tests workflow installs GNU diff on Windows and
  Linux and compares them; on macOS the tests end Inconclusive.

## Consequences

Good: the output matches in every case measured, and large, very different files end in seconds. Bad: the rules are fitted,
so an input unlike those tried could still be shown differently; a new difference is a new probe, not a look at the source.
