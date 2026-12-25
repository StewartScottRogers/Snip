# ADR-0329 — snip data -I replaces a file only with the complete output of a run that succeeded

- **Status:** Accepted; for `snip data`, bytes that are not UTF-8 are kept by ADR-0420
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-703)

## Context

`-I` is the one Miller flag that rewrites the user's files. Measured with mlr 6.24.0 on Windows, on copies: each file is a run of its own,
whose output goes to `mlr-in-place-<number>` beside it and is then renamed over it. A symbolic link is replaced by a file, and what it led to is not
changed. The verbs are built once more than there are files, so `put -v` prints its tree that often. `tee > stdout` and
`emit > stdout` go to standard output; `print`, `dump` and their `> stdout` go to the file.

mlr can lose data in ways snip should not copy: it leaves its temporary file after a failure, writes `.zst` files it cannot read
back, and `-I tee x.csv x.csv` empties `x.csv` before reading it. snip has a way of its own to lose data: bytes that are not UTF-8 become U+FFFD (BL-640).

## Decision

- **The original is only read.** The output goes to a new file in the same folder. It is made with `FileMode.CreateNew`, which neither opens an
  existing file nor follows a link; a name that is taken is left alone and another is tried. Off Windows only the user may read it until
  it is complete, when it gets the original's mode. It is flushed to the disk, closed, and moved over the original in one step.
- **It is moved only when the record stream ran and the exit code is 0.** In every other case, an unexpected exception included, the
  new file is deleted and the original stays.
- **Input may not be lost silently.** Most of Miller's readers take an input that fails as it is read for one that has ended. With `-I` such
  a failure, and bytes that are not UTF-8, stop the run with an error. This also covers `join`'s left file, whose text goes into the file.
- **`SideEffectGate`** is asked before the new file is made.
- **`tee`, `split` and redirects may not write the file being rewritten.** That is an error, and the file is kept.
- **Compression:** `.gz` and `.z`, or `--gzin` and `--zin`, are compressed again. `.zst` is refused like `.bz2`.
- **Folders, pipes and devices** that have no position to go back to are refused.
- **As mlr:** a link is replaced by a file, a read-only file is an error on Windows and is replaced elsewhere, and a file named twice is rewritten twice.

## Consequences

- A program killed during a run leaves its `mlr-in-place-<number>` file; the original is whole.
- As with mlr, the new file belongs to the user who runs snip, and hard links and Windows permissions set on the file itself are not carried over.
- The file being rewritten is known by its path: `tee` to another name of it, through a link, is not noticed.
- The check that builds the verbs first leaves out `tee` and `split`, so with a missing input file and a `tee` that cannot open its
  own, snip names the input file where mlr names the other.
- ADR-0420 keeps bytes that are not UTF-8, so only JSON input is still refused for them.
