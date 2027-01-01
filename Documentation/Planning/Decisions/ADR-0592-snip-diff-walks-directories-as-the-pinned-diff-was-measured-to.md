# ADR-0592 — snip diff walks directories and ignores differences as the pinned diff was measured to

- **Status:** Accepted
- **Date:** 2026-12-30
- **Decided by:** Claude under Stewart's delegation

## Context

BL-1030 adds directory comparison and the commonly used options to `snip diff`. diffutils' source is never opened (ADR-0590),
so each rule below comes from GNU diff's manual and from running the pinned Windows x64 binary on 2026-12-30.

## What was measured

- Names are compared and listed in the order of their characters (`B` < `_` < `a` < `a-b` < `ab`) in the `C` and `C.UTF-8`
  locales. `en_US.UTF-8` gave another order (`_ a ab a-b B c`). Names match exactly, on Windows too.
- A directory's difference is headed by `diff`, the options as written (quoted as a shell reads them) and the two names
  (quoted as in a `---` line); `--label` stands for the name there, and raw in messages and `---` lines.
- `recursive directory loop` is reported only when both sides hold a directory already being walked (or one side is absent).
  A loop on one side alone is followed as far as the other side goes.
- A link that leads nowhere is an error when its name is compared, also with `-N`.
- `-N` beside an operand that is not there: a missing second directory is compared as empty; a missing first one ends with
  `Is a directory`.
- `-x` and `-X` match names alone as `fnmatch` does; `?` is a byte in `C` and a character in UTF-8. The Windows build takes
  the CR of each line of an `-X` file.
- `-uN` with a first operand that is not there dates both `---` and `+++` at the epoch, on Windows and Linux.
- `-w`, `-b` and `-Z` take the newline as white space, so a missing one is ignored; `-i`, `-E` and `--strip-trailing-cr` do
  not. `--strip-trailing-cr` takes a CR only before a newline, and the output is without it.

## Choices

- Names are ordered by character in every locale: the pinned builds collate by two different systems, and .NET has neither.
- The walk keeps its own stack, so depth costs no call stack. It only reads, so it asks neither `SideEffectGate` (nothing is
  written or started) nor `UserSettingsGate` (no variable or configuration file sets an option).
- A pipe, socket or device found in a directory is named and never opened, so a walk cannot wait for ever. A pipe named as
  an operand is still read, as a shell's `<(command)` gives one.
- A character device is not compared with another by its number; the two are only named.
- Not ported, ending with exit code 2: `-c`, `-C`, `-e`, `-f`, `-n`, `-y`, `-p`, `-F`, `-B`, `-I`, `-d`, `-l`, `-S`, `-t`,
  `-T`, `--no-dereference`, `--ignore-file-name-case`, `--from-file`, `--to-file`, `--color` and the group and line formats. *Superseded:* ADR-0593 to ADR-0595 ported all of these
  but `-l` and `--no-dereference`.

## Consequences

Good: two folders compare with diff's bytes; the differential tests passed on Windows x64 and Linux x64. Bad: the
rules were probed one by one on Windows only, so a case no test holds could differ on Linux.
