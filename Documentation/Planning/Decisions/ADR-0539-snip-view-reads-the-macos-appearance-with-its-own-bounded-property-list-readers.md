# ADR-0539 — snip view reads the macOS appearance with its own bounded property list readers

- **Status:** Accepted
- **Date:** 2026-12-27
- **Decided by:** Claude under Stewart's delegation (BL-597)

## Context

Under `--theme=auto:system` on macOS bat 0.27.0 (`src/theme.rs`) reads `AppleInterfaceStyle` from
`~/Library/Preferences/.GlobalPreferences.plist` through the plist crate: `Dark` is the dark colour scheme, any other value
or no key the light one, and a file that cannot be read or holds no dictionary gives none. The base class library reads no
property lists, and the file is input that may be broken or hostile.

## Decision

- **Two readers of our own**, in `Snip.Bat.ColourSchemes`: binary (`bplist00`) and XML. Each looks only for that one key.
- **Bounded.** A file over 16 MiB, or with no length (a FIFO, a device), is not opened. The binary reader checks every
  object the top one reaches, without recursion: a cycle, a reference, offset or length outside the objects, an unknown kind,
  or more references than the file has bytes makes the file unreadable. The XML reader builds no tree and reads no DTD.
- **The old ASCII form is not read.** macOS writes this file in the binary form.
- **A call through the MCP server reads it too**, when its arguments ask for `auto:system`. It says how the computer is set
  up, as the time zone does (ADR-0440); it is not a file of bat's options.
- **Without `HOME` there is no colour scheme.** bat would ask the user database.

## Consequences

Not measured on macOS: the behaviour follows bat's source. A file larger than 16 MiB gives the default dark theme.
