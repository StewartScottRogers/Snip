# ADR-0239 — snip view's --diagnostic describes Snip, its --acknowledgements list what Snip bundles, and cache --clear deletes only bat's three files

- **Status:** Accepted; what `cache --build` and `cache --clear` do is replaced by [ADR-0355](ADR-0355-snip-view-keeps-custom-syntaxes-and-themes-in-one-checked-file-of-its-own.md)
- **Date:** 2026-12-22
- **Decided by:** Claude under Stewart's delegation (BL-297)

## Context

ADR-0134 left `--diagnostic`, `--acknowledgements`, `--generate-config-file` and `bat cache` not yet ported. They were measured with
the pinned `bat.exe` (0.27.0, Windows x64), its config and cache directories pointed at a temporary directory, and translated from
bat's `main.rs`, `config.rs` and `assets.rs` at a1a7917 and the crates `Documentation/Product/Upstreams/Bat.md` lists. Two of them
print facts about bat's own binary, which would be false of Snip, and two change files in the user's profile.

## Decision

- **`--diagnostic` prints bat's sections, in bat's order, layout and wording, and is true of the program that runs.** Three things differ:
  - *Command-line* is `snip view` and its arguments, not the executable's path, which in the .NET API and the MCP server is another
    program's.
  - *Compile time information* gives the .NET runtime, family, operating system, architecture, pointer width and endianness of the
    running program. bat's profile, target triple, CPU features and host describe how rustc built `bat.exe`, so they are left out.
  - *Less version* is left out where no program may run (ADR-0213), and the terminal is not asked for its colours there. The call did
    not ask for either, so neither counts as a refusal.
- The *System Config file* section reports the file bat reads for every user, whose options Snip reads too, before those of the user's file.
- The report holds the values of 23 environment variables and the text of the config files, as bat's does. `snip --ai-help` says to read it before sharing it.
- **`--acknowledgements` prints the notices of what Snip holds**, in bat's layout: bat, the crates translated, then every
  notice embedded beside a syntax or theme. bat leaves out licences that ask for no notice; Snip prints every one, so no list has to be judged. `BatAcknowledgements.Text` is public, the one place that
  builds the text, so a notices file can take it from there.
- **`cache --clear` deletes `themes.bin`, `syntaxes.bin` and `metadata.yaml` in the cache directory, by those names, and nothing else**,
  as bat does. It is bat's own directory, so it clears a cache bat built. A link of one of those names is deleted, never what it points
  to. A read-only file is deleted on Windows, as bat does it, by clearing the attribute first.
- **`cache --build` answers not yet ported** (exit 2). bat's cache files are Rust's serialised structures of its own
  engine; Snip needs a format of its own and must then load it in every run, which is a task of its own (BL-648). Until then
  Snip reads no custom syntax or theme, so a cache built by bat changes nothing in `snip view`.
- **Changes to the disk are in `DiskBatUserFiles` alone**, and each asks `SideEffectGate` just before it is made.

## Consequences

- Not measured, because there is no pinned binary here for Linux and macOS: their error texts and system names follow the sources of Rust's
  standard library and the sysinfo crate. macOS may word the deletion of a directory differently.
- A pager that cannot be started gives `Could not run command '...'` without the system's reason, and output that is not UTF-8
  shows replacement characters where bat gives an error.
- Two Apache-2.0 and MIT `NOTICE` files (Idris2 and PureScript) that bat prints were missing from Snip's embedded notices. They are
  embedded now, and `Import-BatSyntaxes.ps1` copies such files.
