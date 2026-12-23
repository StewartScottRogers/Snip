# Snip.Bat.Options.UnitLibrary

bat 0.27.0's command line, `BAT_OPTS`, the `BAT_*` variables and the config file, parsed into one
`BatOptions` record (or `BatCacheOptions` for `bat cache`), with clap's error messages and exit
code 2. Part of the bat port behind `snip view`.

Follow the root CLAUDE.md and `Original/Bat/Snip.Bat.UnitLibrary/CLAUDE.md` (licence, scope).
Keep this project's own rules here, at most 8,192 characters.

- The option table (`BatArgumentTables`) follows `bat --help` and `bat cache --help` of the pinned
  release; overrides, conflicts and the options that cannot repeat were measured with the binary.
- Every error text here was measured with the pinned `bat.exe`; measure again before changing one.
- `--version` ends the parse where it stands (`BatArgumentSpec.EndsParse`): errors before it win, nothing after
  it is checked, and on the command line it also comes before `BAT_OPTS`, the config file and `BAT_*`.
- Environment variables and the config file come in through the seams `BatOptionsParser.Parse`
  takes; nothing here reads the process environment or the disk.
