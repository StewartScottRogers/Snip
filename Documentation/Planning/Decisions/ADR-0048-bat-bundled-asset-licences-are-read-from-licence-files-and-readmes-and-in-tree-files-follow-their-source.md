# ADR-0048: bat's bundled asset licences are read from licence files and READMEs, and in-tree files follow their source

- Status: Accepted; point 5 replaced by ADR-0271
- Date: 2026-12-17
- Decided by Claude under Stewart's delegation (BL-105)

## Context

ADR-0044 lets a bat syntax or theme be read or embedded only after its licence is recorded in
`Documentation/Product/Upstreams/Bat.md`. Measuring bat v0.27.0 raised four questions that rule
does not answer: some submodules have no licence file but state a licence in their README; some
have neither; bat's own tree holds 51 `.sublime-syntax` files and 3 themes with no licence file
of their own; and `assets/patches` changes some assets.

## Decision

1. **Licence source.** A submodule's licence is its licence file (`LICENSE`, `LICENCE`,
   `COPYING`, any case or extension) at the commit v0.27.0 pins. With no licence file, a licence
   statement in its README at that commit counts (Strace: MIT, Gomod: WTFPL, DarkNeon:
   CC BY-SA 3.0).
2. **No licence, no embedding.** A submodule with neither is all rights reserved and marked
   `no`; ADR-0044 then leaves it out and lists it in `KnownDifferences.txt`.
3. **In-tree files follow their source.** A file in bat's `assets/syntaxes/02_Extra` with the
   same name as a `02_Extra` submodule is bat's conversion of that submodule's grammar and takes
   its licence, including `no`. Any other in-tree file was added to bat directly (its commit
   history shows no submodule) and is bat's, under MIT OR Apache-2.0, unless the import task finds
   a licence notice in the file's own header, which it then records.
4. **Patches** in `assets/patches` are bat's, MIT OR Apache-2.0, and never change the licence of
   the asset they patch.
5. **CC BY-SA 3.0** allows embedding with attribution; the theme stays under CC BY-SA 3.0, and
   the import task says so in the acknowledgements.

## Consequences

- 117 of 131 syntax rows and all 17 theme rows may be embedded; 14 syntaxes (Assembly (ARM),
  F#, Fortran, INI, Jinja2, LESS, Racket, TodoTxt, Verilog, ssh-config and the in-tree
  conversions of four of them) are known differences once the import tasks land.
- Reading a README's licence section is the only content read beyond licence files; no syntax
  or theme content is read to decide a licence.
