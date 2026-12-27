# ADR-0485: The snip executable writes a Windows console as UTF-16 with WriteConsoleW

- Status: Accepted
- Date: 2026-12-26
- Decided by Claude under Stewart's delegation (BL-774)

## Context

ADR-0141 left output to a console going through .NET's console writer, which encodes it in the console's code page, so a character the
code page lacks showed as `?`. In a pseudo-console with code page 437 the pinned bat 0.27.0 shows Japanese text, an emoji and the line
feed sign of `-A`, and `snip view` showed `?` for each. The upstreams hand such a console UTF-16 through `WriteConsoleW`.

## Decision

- Where standard output or error is a Windows console, `Snip.Console` puts a `WindowsConsoleWriter` in its place with `Console.SetOut` or
  `Console.SetError`. It writes through `WriteConsoleW`, at once, and holds only a high surrogate that ends a write until the next one.
- `Console.Out` and `Console.Error` are then those writers, so the commands that ask `ReferenceEquals(output, Console.Out)` to know
  they write to a terminal still get the right answer. `MakeWindowsConsoleActOnEscapes` (ADR-0450) wraps them afterwards.
- The console's code page is neither set nor relied on for this output, so nothing has to be restored, also after Ctrl+C.
- It is the executable's own, for every command, as ADR-0450 is: the .NET API and the MCP server leave the process's console alone.
- Redirected streams stay as ADR-0141 has them, and off Windows ADR-0185 still holds. Input is not changed.

Not chosen: `Console.OutputEncoding = Encoding.Unicode`, which also makes .NET call `WriteConsoleW` and leaves the code page, but turns
every raw stream of `Console` into one that reads its bytes as UTF-16; and setting code page 65001, which changes the user's console.

## Consequences

- This replaces what ADR-0141 says about writing to a Windows console. The rest of it stands.
- Every character now reaches the console as the command wrote it. What Snip shows as text at a terminal (ADR-0415, ADR-0452) it turns
  into text before writing, so that is unchanged. What it passes on, as the upstreams do, now arrives also where the code page had turned
  it into `?`: C1 controls in content and lines, and in the names and attribute names of `snip list` until BL-942 shows them as text,
  as a console with code page 65001 was already given them.
- Bytes written to a stream of the console itself, not to `Console.Out` or `Console.Error`, are still read in the code page. Only
  `snip fuzzy`'s message when `become` cannot start a program is written so.
- `BatWindowsConsoleTextTests` compares the screens of `snip view` and bat under code page 437.
