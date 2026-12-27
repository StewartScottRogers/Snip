# ADR-0141: The snip console reads and writes redirected streams as UTF-8

- Status: Accepted; for `snip data`, bytes that are not UTF-8 are kept by ADR-0420; writing to a Windows console is ADR-0485's
- Date: 2026-12-18
- Decided by Claude under Stewart's delegation (BL-164)

## Context

`Snip.Console` handed the commands `System.Console.In`, `Out` and `Error`. On Windows those encode
and decode in the console's code page (437 or 1252 on most machines), so with output redirected to a
file or pipe every non-ASCII character a port wrote came out as `?` or a code page byte, and a pipe
of UTF-8 into `snip fuzzy -f e` matched nothing. Measured under `chcp 437` against the pinned
binaries: `fzf --help` (`┈`, `▌`, `··`), `fzf -f e` on `é`, `eza -T`, `fd` and `gdu -n -p` on a
tree holding `café` and `näme.txt` all write UTF-8 without a byte order mark, whatever the code page,
and snip differed on each. The upstreams read standard input as raw bytes, passing a byte order mark
through as text.

## Decision

When standard input, output or error is redirected, `Program.Main` reads or writes it through a
`StreamReader` or `StreamWriter` over the raw standard stream (`Console.OpenStandard*`), encoding
UTF-8 without a byte order mark. The reader does not detect byte order marks, so a leading
`EF BB BF` reaches the command as U+FEFF and is written back as the same bytes. The writers flush
every write, as `Console.Out` and `Console.Error` do, so the order of standard output and error and
the streaming of long output are unchanged.

A stream still attached to the console keeps the console's own reader or writer: writing UTF-8
bytes to a console whose code page is not 65001 shows them as mojibake, which is worse than the
code page's own rendering. The commands that ask whether they write to a terminal
(`ReferenceEquals(invocation.Output, Console.Out)` in eza and gdu) still see the console writer.
`Console.SetOut` is not called, so the process-wide console state is left alone (off Windows ADR-0185 changed this).

## Consequences

`snip` output redirected to a file or pipe is byte-identical to the upstreams' on every platform
(`snip fuzzy --help > file` matches `fzf --help > file` under code page 437). On Linux and macOS,
where the console encoding already follows the locale and is usually UTF-8, a non-UTF-8 locale no
longer changes redirected bytes either.

Invalid UTF-8 on standard input is decoded to U+FFFD, where the upstreams pass the raw bytes through;
no port yet handles text as bytes, so that difference is left for when one does. Writing to a
Windows console still goes through the console's code page, where the Rust upstreams write UTF-16
through `WriteConsoleW`, so characters outside the code page show as `?` on screen (never in a file
or pipe).
