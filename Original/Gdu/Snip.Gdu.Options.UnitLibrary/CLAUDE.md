# Snip.Gdu.Options.UnitLibrary

gdu 6.0.0's command line (cobra/pflag syntax) and its YAML config file, parsed into `GduOptions`,
with gdu's own error messages; also gdu's checks of flags that contradict each other
(`GduOptionsValidator`) and its time filter values (`GduTimeFilter`). Part of the gdu port behind
`snip disk`. Translated from gdu's `cmd/gdu/main.go`, `cmd/gdu/config.go`, `cmd/gdu/app/settings.go`
and `internal/timefilter/timefilter.go` at tag v6.0.0 (MIT; see `Snip.Gdu.UnitLibrary/CLAUDE.md`).

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

- The file system and the home directory come in through `IGduConfigFileSystem`; never read the
  environment or the disk directly here. The edge (`Snip.Gdu.UnitLibrary`) supplies the real one.
- The YAML reader is hand-built and reads only what gdu's config file needs: block and flow
  mappings and sequences of scalars, comments, plain and quoted scalars. ADR-0040 records the
  syntax errors it reports.
- Messages carry no `Error: ` or `gdu: ` prefix the caller adds, except `ConfigMessages`, which are
  whole stderr lines as gdu prints them.
