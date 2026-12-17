# ADR-0084 — bat's 02_Extra syntaxes are imported per repository with their licences

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-137)

## Context

bat 0.27.0 builds its syntax set from every `.sublime-syntax` file under `assets/syntaxes`, so
under `02_Extra` it takes the files of 79 submodules and 51 files in its own tree (two of whose
patches, `Groff` and `MediaWiki`, apply there). Bat.md marks 10 submodules and the 4 in-tree
conversions of them Embed no (no licence). ADR-0069 decided how BL-136 imported `01_Packages`;
this records what the `02_Extra` import added.

## Decision

- **Layout.** Each submodule's files go to `Assets/Extra/<submodule>/`, keeping their paths in
  the submodule (`Assets/Extra/Groff/Man Page/Man Page.sublime-syntax`); bat's own files go to
  `Assets/Extra/` as they sit in bat's `02_Extra` (`Assets/Extra/CSV/TSV.sublime-syntax`). Licences
  go to `Assets/Acknowledgements/02_Extra/<submodule>/`, and bat's `LICENSE-MIT` and
  `LICENSE-APACHE` (its own files are MIT OR Apache-2.0) to `Assets/Acknowledgements/02_Extra/`.
- **Every `.sublime-syntax` file a licensed submodule holds is embedded**, wherever it sits in the
  repository (`CFML/syntaxes/testbox.sublime-syntax`, `SmartVHDL/navbar.sublime-syntax`), because
  bat's build takes them all. A submodule holding only a `.tmLanguage` contributes only its
  licence, for bat's in-tree conversion of it.
- **`Import-BatSyntaxes.ps1` gained four things**, each needed by one source: `-PatchRoot` (bat's
  own tree is staged at `syntaxes/02_Extra/` so its patches find their files), `-GitHost
  codeberg.org` (Zig is pinned on Codeberg; its Gitea API has the same tree and blob shapes),
  `-LicenceFiles` (Gomod and Strace state their licence only in their README, which is copied as
  the acknowledgement), and licence names `LICENCE` and `LICENSE-<word>` (SublimeJQ, bat's own).
- **Measured** against the pinned binary: every name `bat --list-languages` prints is an embedded
  definition's name, a syntax Bat.md marks Embed no, or `Plain Text`; the embedded definitions bat
  does not print are hidden or have no file extensions.

## Consequences

- A unit test pins the 121 `Assets/Extra` resource names, one SHA-256 over their bytes and the 77
  acknowledgement names, and checks the two patches and the leaving out of every Embed no syntax.
- Five of the definitions (CMake, Fish, Julia, MediawikiNG, cmd-help) do not load through
  `SyntaxDefinitionLoader` yet; BL-138 makes every embedded definition load.
