# ADR-0313 — snip disk's file viewer reads beside the UI, holds 64 MiB, and shows errors that can be closed

- **Status:** Accepted
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-540)

## Context

gdu 6.0.0's `v` shows the selected file in the place of the listing. It reads 501 lines, and as many again when a key goes down
near the end of them, on the UI's own thread, and it keeps every line. It opens gzip, bzip2 and xz files by their first bytes.
"Measured" is the pinned gdu in a pseudo-terminal, on Windows and Linux; "source" is its `internal/tui/show_file.go`.

## Decision

- **The text, the parts, the keys and the rows are gdu's**: a line of over 4096 bytes is cut into pieces of that length, each byte
  that is not UTF-8 is one U+FFFD, characters that take no columns are left out (so no escape sequence, C1 control or direction mark reaches
  the terminal), G goes to the end of what has been read and End does so without reading on.
- **Only a regular file is opened** (measured): its kind is asked first, so that a pipe or a device never blocks. Opening is for
  reading only and lets other programs write, rename and delete the file.
- **Reading runs beside the UI.** gdu stands still while it opens and decompresses. Here the listing stays until the first part is there, keys
  typed meanwhile wait and are then acted on in order, and q, Escape and Ctrl+C act at once: the read is stopped at its next
  access to the file, also in a compressed file that never gives any text.
- **At most about 64 MiB of lines are held.** After that the lines farthest above are let go; g reads the file from its start
  again, and going up past what is held says so. A file that decompresses to gigabytes, or that is one line, costs no more than that.
- **An error while reading can be closed.** gdu shows one found in the first part only after the file is left, on an empty screen whose
  dialog takes no key (measured), so the only way on is to quit. Here that dialog is over the listing and closes. An error in a later part
  is over the text at once, as gdu's.
- **gzip is checked as Go checks it** (CRC, length, what follows a member), which `GZipStream` does not. xz files go through gdu's own check
  first (`internal/xzcheck`): the structure from the end, and no dictionary over 64 MiB. bzip2 and xz are decoded by `Snip.Decompression`.
- **Line breaks follow UAX #14** as github.com/rivo/uniseg v0.4.7 does for tview. The base class library has no table of the classes: they are listed
  for ASCII, Latin-1 and common punctuation, and taken from the general category and the width for the rest.

## Consequences

- Damaged data is described less exactly than by gdu where the shared decoders do not say more: `bzip2 data invalid`, `xz: corrupt
  input`, and `flate: corrupt input` without the offset. Of a gzip file cut in the middle, snip may show a few more characters than gdu.
- An xz file with a filter that `Snip.Decompression` lacks (delta) is answered with an error that names the filter.
- A row may end elsewhere than gdu's in scripts whose class the general category does not tell, such as Thai or Hangul.
- Archives are not browsed in the terminal UI yet (BL-605). There, gdu answers `v` with `Viewing content is not supported in archives`.
