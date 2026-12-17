# Snip.Duff.UnitLibrary

`snip duplicates`: the duff port's command (https://github.com/elmindreda/duff). Wiring only: it composes the Duff part libraries beside it and returns duff's own exit codes. Packed as `Snippy.Duff`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Licence and attribution

duff 0.5.2 is under the zlib/libpng licence, confirmed on 2026-12-17 from `COPYING`, `README` ("Duff is licensed under the zlib/libpng license") and the header of `src/duff.c` at tag 0.5.2 (ADR-0003). GitHub detects no licence (`NOASSERTION`) only because `COPYING` is not a standard licence file name. Its bundled `src/sha*.c` (sha-asaddi, Allan Saddi) are BSD-2-Clause; Snip uses the BCL's `System.Security.Cryptography` instead and never translates them.

**The port may read duff's source** and translate it to C#: the zlib licence allows altered versions, provided they are plainly marked as altered and do not misrepresent their origin. Snip's C# is such an altered version. Evidence in `Documentation/Product/Upstreams/Duff.md`.

Whatever ships code derived from duff carries this notice (an acknowledgment is appreciated, not required; the marking of the altered version is):

> snip duplicates is an altered C# port of duff 0.5.2, not the original software.
> duff - Duplicate file finder
> Copyright (c) 2005 Camilla Berglund <elmindreda@elmindreda.org>
> Licensed under the zlib/libpng licence.

## Oracle

duff publishes no release binary (ADR-0015), and no pinned binary exists to measure. Until one is built from tag 0.5.2, its behaviour is read from that tag's source and man page (ADR-0032), and its differential tests end Inconclusive.
