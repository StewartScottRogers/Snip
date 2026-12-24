# ADR-0215 — snip disk browses archives with its own zip and tar readers, and bounds what they read

- **Status:** Superseded by ADR-0343 in stopping at bzip2 and xz tar files, and by ADR-0346 in leaving out the terminal UI; the rest stands
- **Date:** 2026-12-22
- **Decided by:** Claude under Stewart's delegation (BL-279)

## Context

gdu 6.0.0's `--archive-browsing` shows zip, jar and tar files (plain, gzip, bzip2, xz) as directories. Which archives it
shows, and with what sizes and times, follows from Go's `archive/zip`, `archive/tar` and `compress/gzip`: an archive they
refuse is counted as a file. Measured on 5,297 whole, cut and altered archives:

- A plain listing (`-n` without `--top`, `--depth`, `--db` or `--sequential`) shows no archive's contents: gdu uses a
  quicker scan for it that opens none. `--output-file` does show them.
- `System.IO.Compression.ZipArchive` hides the extra-field times and the system an entry comes from, which gdu's times
  and directories depend on. `System.Formats.Tar` refuses other archives than Go does and does not bound the metadata.
- `GZipStream` ends quietly where a file was cut off, so half an archive would look like a whole one.

Archives are hostile input. A few kilobytes can name millions of entries, or directories nested deep enough to exhaust
.NET's stack; Go's grows.

## Decision

- **The headers are read by translations of Go's readers** (go1.27.4, the release gdu 6.0.0 was built with) in
  `Snip.Gdu.Scanner.Archives`: a zip's central directory and a tar's headers. gzip is `GZipStream`, given the file and
  then a member of Snip's own: only a whole file lets that member's marker through.
- **Nothing is extracted**, and no zip entry is decompressed. A tar.gz is decompressed in memory, a block at a time.
- **An archive over a limit is counted as a file.** gdu's limits hold: 1,000,000 entries, 1 MiB of metadata for a tar
  entry. Snip adds: directories 1,000 deep, 400 million characters of paths in all (100 more counted for each item),
  no negative size, and sizes that add up within 64 bits, where gdu shows a negative total.
- **Archives are browsed after the walk**, replacing files in the scanned tree before its totals are computed.
- **bzip2 and xz tar files stop the run** with exit 2 and the file's name, in a run where gdu would show their contents:
  listing one as a file would be a wrong answer that says nothing. csvkit's readers must move to `Shared/` first
  (ADR-0004). In the terminal UI the option stays unported, as its keys must first refuse what lies in an archive.
- **`DiskItemOrder` takes a base name from an item's name, not its path**: on Windows gdu joins a file's path inside an
  archive with `/`.

## Consequences

Known differences from gdu, all on damaged or hostile archives except the first:

- Names that are not UTF-8 are shown with U+FFFD; gdu writes their raw bytes.
- A tar.gz whose only damage comes after the tar data, such as a wrong gzip checksum, can stay a file, where gdu stops
  reading before it (37 of the 5,297).
- A file with holes whose map is damaged is browsed; gdu counts such an archive as a file.
