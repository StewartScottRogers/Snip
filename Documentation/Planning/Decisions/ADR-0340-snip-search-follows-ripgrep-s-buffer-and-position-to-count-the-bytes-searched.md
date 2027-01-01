# ADR-0340: snip search follows ripgrep's buffer and position to count the bytes searched

- **Status:** Accepted
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-484)

## Context

`--stats` and `--json` tell how many bytes were searched. `snip search` counted the bytes it had read from the file and cut the number at
the end of the last line reported or at the NUL byte. rg gives its searcher's position, which is something else. Measured on the pinned
rg 16.0.0 (Windows x64), and explained by `line_buffer.rs`, `glue.rs` and `core.rs` in its `crates/searcher`:

- When a NUL byte ends the search of a file a walk found, the number is where rg's buffer began when the NUL was read: 65,523 for a NUL
  at 65,536 or at 100,000. With `-A`, `-B` or `-C` the buffer keeps the lines it may still print and one more, so the number is smaller.
  The buffer holds 64 KiB and grows to three times its size for a line that does not fit.
- When rg stops early (`-m`, or a line after a NUL byte in a named file), the number depends on how it looks for matches. Through whole
  buffers it is past the last match; under `-v` it is past the next matching line, which rg finds before it reports the lines before it, and
  after `-m` mostly at the end of the buffer. It tests one line at a time with `-P`, `--passthru` and `--stop-on-nonmatch`, and when
  the pattern names the start or end of the text (`\A`, `\z`, `(?-m)^`); then it is at the end of the last line tested.
- A memory-mapped file is one buffer, so "the end of the buffer" is its length. A NUL byte before the position cuts the number there.
- Under `-U`, when matches may cross lines, the number is past the match after the last one reported, and after `-m` the whole text.
- A file in another encoding is counted after decoding, without its byte-order mark. rg decodes the three bytes it looks at for a mark, and
  then 8 KiB at a time, and looks for a NUL in each piece. Half a surrogate pair followed by half a code unit at the end is one U+FFFD.
- Standard input comes through Rust's own buffer: 12,284 for `-v -m1` on lines where a file gives 65,523. That buffer is 12 KiB on Windows.

## Decision

- `LineReader` keeps, fills and grows its buffer as rg's does. That also decides which lines are searched before a NUL is found.
- `LineSelection` follows rg's position from line to line, and `InvertedSearchPosition` does under `-v`. `RipgrepMatcher.TestsLinesOneByOne`
  says which way rg looks for matches.
- The caller gives `LineSearcher.Search` a `SearchProgress` and asks it for the number after the search, only when it is printed. No file is
  read twice and none is held in memory for it. Under `-v` with `-m` or after a NUL byte, a mapped file may be read on for the next
  matching line, as rg does; its length comes from the file system.
- `TranscodingStream` replaces .NET's transcoding stream, whose pieces are of another size, and `RustBufferedInput` gives standard input in
  the pieces Rust does. Off Windows its size is 8 KiB, the Rust standard library's default; that was not measured.
- The stream that counted the bytes read (`CountingStream`) is gone. What it did before each read is now `SearcherOptions.BeforeRead`.

## Consequences

- Of 29,624 command lines over 56 files, 283 differ from rg only in this number, all with `-v --stop-on-nonmatch`, where rg passes over the first
  matching line instead of stopping there, and prints other lines too (BL-755; it passes over it since, ADR-0519).
- Also right now, because they depend on the same things: which lines are printed before a NUL byte is found in a file with context, in
  UTF-16 and in standard input; `-E` with an encoding other than UTF-8 on a file with a UTF-8 mark; context after `-m` with `-P`,
  which rg never prints as matches; and the separator before the binary file message of a mapped file.
- From a pipe, what one read gives depends on the pipe and on the program that writes, and it moves the number, and the lines printed before a
  NUL byte is found, when a NUL byte or `-v -m` ends the search. With `-z`, rg reads gzip's output 32 KiB at a time, as gzip writes it,
  because the program's standard output is a pipe of 64 KiB (measured with `GetNamedPipeInfo`). The pipe .NET's `Process` makes holds
  4 KiB, so on Windows snip starts these programs with `WindowsSpawn` and asks for 64 KiB (BL-755). On standard input from `cat`, one of the compared command lines differed; rg gave one number 12 times.
