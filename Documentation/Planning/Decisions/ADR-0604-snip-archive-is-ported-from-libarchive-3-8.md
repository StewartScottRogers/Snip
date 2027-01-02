# ADR-0604 — `snip archive` is ported from libarchive 3.8, which is BSD-licensed

- **Status:** Accepted
- **Date:** 2027-01-02
- **Decided by:** Stewart (that `archive` is the next command: "sign off snip diff and start archive"); the rest by the Snippy
  Cookbook Author (scope) and Claude under Stewart's delegation (licence record and names)

## Licence (ADR-0003)

libarchive's `COPYING` at v3.8.12, read 2027-01-02: two-clause BSD for the C sources and documentation. Excepted there: the
`compress` filters and `mtree.5` (3-clause UC Regents in part), `archive_parse_date.c` (public domain) and the BLAKE2 files.
Checked headers: `tar/bsdtar.c`, `tar/read.c`, `tar/util.c`, the tar and zip readers, `archive_pathmatch.c` and
`archive_match.c` are BSD. Snip may read and port them, keeping each file's copyright notice; check the header of any other
file before porting it.

## Names

`Original/Archive`, `Snip.Archive`, as `snip diff` did. The package name `Snippy.Archive` is new: nothing is published under it
before Stewart approves it with the release request.

## Reference runs

Every run of `bsdtar` or `snip` made for comparison has closed or given standard input, a time limit and a memory limit. No
download of `bsdtar` by a workflow happens before Stewart approves it (ADR-0015).
