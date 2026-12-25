# ADR-0355 — snip view keeps custom syntaxes and themes in one checked file of its own

- **Status:** Accepted; replaces what ADR-0239 says of `cache --build` and `cache --clear`
- **Date:** 2026-12-24
- **Decided by:** Claude under Stewart's delegation (BL-648)

## Context

`bat cache --build` reads `.sublime-syntax` and `.tmTheme` files and writes `themes.bin`, `syntaxes.bin` and `metadata.yaml`: Rust's
serialised structures of bat's own engine, tied to bat's version. Snip cannot use them. Its engine is built from the same source files, so it
needs a cache of its own, and a place for it that leaves bat's alone. The sources and the cache are untrusted: a syntax may come from the web, and
a cache directory may be shared. bat's behaviour was measured with the pinned `bat.exe` (0.27.0, Windows x64), its directories pointed at a
temporary directory.

## Decision

- **Place.** One file, `snip-assets.bin`, in bat's cache directory (`BAT_CACHE_PATH`, else the default) or `--target`. The sources are those bat reads:
  `syntaxes` and `themes` in the config directory or `--source`. Snip never reads, writes or deletes bat's three files.
- **Format.** The 16 bytes `snip view cache\n`; the format's number, 1; the SHA-256 of the rest; whether the built-in assets are left out (`--blank`);
  then the themes and the syntaxes, each a name and the text of its source file. Numbers are 32 bits, little-endian, and each text is its length
  and UTF-8. The built-in assets are not in it. Keeping the text, not parsed structures, means that reading the cache is copying text, that no
  type is ever made by name, and that a change to the engine needs no new format. A custom syntax is parsed again in each run that needs it.
- **Reading.** A file of another format number gives bat's error for a cache of another version, with Snip's commands (exit 1). A damaged, cut or unreadable
  file gives a warning, and the run goes on with the built-in assets. The hash finds damage; it does not say who wrote the file. So every count
  and length is checked, a name with a control character is refused, and the texts are parsed within the same limits as at the build.
- **Building.** Everything is read and checked first. The file is then written under a new, random name and moved over the old one, so a build that fails
  leaves the old cache as it was. The lines printed are bat's three, with Snip's file name. A syntax that cannot be read fails the build; a theme that cannot be read ends
  the reading of themes and is reported, as in bat. As in bat, syntaxes are read in order of name, and themes in the order the disk gives: that
  order decides which themes a bad one leaves out, down to none, and which of two themes of one name is kept (the last). Measured with
  bat 0.27.0 on tmpfs and overlayfs with the files made in several orders (BL-912).
- **Clearing** deletes `snip-assets.bin` and nothing else, and prints bat's three lines. Neither `--build` nor `--clear` touches a file that lacks the
  format's first 16 bytes, a link or a directory of that name: both say so. bat's own cache is no longer cleared, which ADR-0239 did: Snip does not use it, so it is not Snip's to delete.
- **Building by itself.** As bat, a run that needs the assets, finds custom files and has no cache builds one, and says so on standard error. Where no file may be written
  (ADR-0213, the MCP server) it does not try, uses the built-in assets, and says nothing.
- **Limits.** A source file has at most 2 MiB; a build at most 1,000 syntaxes and 1,000 themes, 16 Mi characters together, 10,000 files and directories looked at, 32 directories deep,
  which also ends a loop of links; a cache file at most 64 MiB. `SyntaxDefinitionLimits` bounds one definition's nesting, items, characters and patterns, each several times what the largest bundled one needs.
  A context that is being included already is not included again, where bat never ends. After three searches that each backtrack for five seconds, the rest of
  that input is printed without further highlighting.

## Consequences

- Differences from bat: under `--blank` a run that needs the default theme gives bat's message as an error (exit 1) where bat panics (exit 101); a damaged cache
  warns, where bat is silent or fails; names and extensions with control characters are refused; an unresolved reference is reported only for custom syntaxes.
- `cache --build --acknowledgements` is not ported: it answers so (exit 2).
- A build that is killed can leave a file `snip-assets.bin.<random>` behind, which nothing deletes.
- A named pipe in the place of a source or of the cache makes a run wait, as it does bat: the base class library cannot tell one from a file.
- Between the check of an old file and its replacement another program could put a file of its own there. Only one who can already write to the directory can do that.
