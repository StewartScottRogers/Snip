# ADR-0270: The five licence questions of BL-614 are answered: three rewrites, one removal, one notice kept

- **Status:** Accepted
- **Date:** 2026-12-23
- **Decided by:** Stewart (BL-642)

## Context

BL-614 collected the notices of all third-party code and data known to be in Snip in
`THIRD-PARTY-NOTICES.txt`. It left five questions for a person. This ADR records the facts as BL-614
found them and what Stewart chose. It gives no legal opinion on any of them.

## Decision

| # | What BL-614 found | Choice | Task |
|---|---|---|---|
| 1 | `JqLalrDriver` in `Snip.Jq.Parser` (ADR-0097) is a C# translation of GNU Bison 3.8.2's parser skeleton, which is GPL-3.0-or-later with Bison's special exception. | Replace it with Snip's own code. | BL-680 |
| 2 | `BivariateMath` in `Snip.Miller.Verbs.Stats` ports Miller's Jacobi eigensolver, which Miller marks "Loosely adapted from Numerical Recipes". Miller ships it under BSD-2-Clause; Numerical Recipes' code is not under an open licence. | Replace it with Snip's own code. | BL-681 |
| 3 | `EzaHelpText` holds eza 0.23.5's `--help` text word for word, measured from the binary. eza is EUPL-1.2, and `Eza.md` says nothing of eza ships in Snip. | Write Snip's own help text. | BL-682 |
| 4 | The DarkNeon theme, embedded in `snip view`, is CC BY-SA 3.0, a share-alike licence. | Remove the theme. | BL-683 |
| 5 | Apple's Libc sources were read and the `JqApple*` classes written from their behaviour (ADR-0211). One of their notices, Berkeley's of 1989, asks for an acknowledgement in advertising. | Keep the notice in `THIRD-PARTY-NOTICES.txt` and change nothing. | none |

- **Two more notices of the fifth kind, decided by Stewart on 2026-12-23.** BL-683 found that David Giffin's notice (xlrd, in
  `snip csv`) and Berkeley's for Apple header files (in the .NET runtime's notices) ask for an acknowledgement in
  advertising too. The answer is the same: both stay in `THIRD-PARTY-NOTICES.txt`, and nothing else changes.

## Why

These were the recommended answers, and Stewart took all five.

- **1 and 2.** Whether Bison's exception covers a translation into C# is a legal reading, and so is what
  Miller's licence means for code adapted from Numerical Recipes. With code of Snip's own, neither
  question needs an answer.
- **3.** With a text of Snip's own, what `Eza.md` says becomes true of the help text too. Option names and
  values are the interface and stay.
- **4.** It is the only bundled theme under a share-alike licence, and `snip view` works without it.
- **5.** The notice is already in the file that ships with every package and release archive.

## Consequences

- This ADR changes no code or data. Each of the first four holds until its task is done, and each task
  records its own ADR, which supersedes or amends the older one it changes (ADR-0097 for Bison, ADR-0048 for
  DarkNeon).
- `snip list --help` and `snip view --list-themes` will then differ from eza's and bat's on purpose:
  exceptions to ADR-0002, listed in `KnownDifferences.txt` by their tasks.
- Rewriting the eigensolver may change last digits of `snip data`'s answers; BL-681 lists any that differ.
- The replaced code and the removed theme stay in git's history, which is not rewritten.
