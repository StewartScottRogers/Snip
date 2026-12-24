# ADR-0334 — snip list escapes the control characters of a name that eza escapes, and no others

- **Status:** Accepted
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-591)

## Context

On Linux and macOS a file name may hold any character but `/` and NUL, so a name can carry an escape sequence to the terminal
that lists it. ADR-0071 left such names unmeasured because Windows cannot make them, and `snip list` printed them raw. eza is
EUPL-1.2, so its source is never read (ADR-0003): everything below was measured by running the pinned eza 0.23.5 on Linux x86_64.

## Decision

- U+0001 to U+001F and U+007F are escaped, with quoting on or off: `\t`, `\n`, `\r`, and `\u{1b}` in lower-case hexadecimal for
  every other. A control character never causes quotes, and an escape stands inside the quotes a name gets for another reason.
- This holds for names, `--absolute` paths, link targets, a FILE's parent and directory headings. In the target of
  `--hyperlink` the same characters are percent-encoded, as before.
- An escape is painted `cc` (`31` by default), neighbouring ones as one span, with the shortest switch to and from the name's
  style. In a broken link's target it is painted `cc` overlaid with `bO`. A heading is not painted.
- The grid counts an escape as the columns it prints.
- **C1 controls (U+0080 to U+009F) are printed raw, as eza prints them**, and so are format and bidirectional characters. A
  terminal that obeys C1 controls in UTF-8 takes U+009B for the start of a sequence. Escaping them would be safer, but
  `snip list` prints eza's bytes (ADR-0002). The width counts a C1 control as no column, as eza's does.
- eza also prints extended attribute names raw under `-l@`, ESC included, and `snip list` does the same.

## Consequences

`NameQuoting.Apply` returns text already escaped, so a caller that prints it without colour needs nothing more. A FILE's parent
reaches `NameCell` through it as one string, so its escapes are painted `lp` where eza paints them `cc`; BL-795 closes that.
