# Snip.Gdu.Options.UnitLibrary

gdu 6.0.0's command line (cobra/pflag syntax) and its YAML config file, parsed into `GduOptions`,
with gdu's own error messages; also gdu's checks of flags that contradict each other
(`GduOptionsValidator`) and its time filter values (`GduTimeFilter`). Part of the gdu port behind
`snip disk`. Translated from gdu's `cmd/gdu/main.go`, `cmd/gdu/config.go`, `cmd/gdu/app/settings.go`
and `internal/timefilter/timefilter.go` at tag v6.0.0 (MIT; see `Snip.Gdu.UnitLibrary/CLAUDE.md`).

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

- The file system and the home directory come in through `IGduConfigFileSystem`; never read the
  environment or the disk directly here. The edge (`Snip.Gdu.UnitLibrary`) supplies the real one.
- The YAML reader is hand-built and reads only what gdu's config file needs: block mappings and
  sequences, one-line flow collections, comments, plain (folded) and quoted scalars, with
  yaml.v3's tag resolution and decoding (`GduYamlDecoder`). ADR-0123 records the subset and how
  its syntax errors get yaml.v3's `line N:`. Measure an error text with the pinned gdu
  (`gdu --config-file x.yaml -np dir`) before pinning it.
- The YAML readers never call themselves: a nested file would overflow the stack, which cannot be
  caught. Open collections go on a heap stack, at most 10,000 deep as in yaml.v3 (ADR-0266).
- What gdu writes from the options is here too, as text only: the config file (`GduConfigFileText`,
  `GduFlagsTree`, `GduYamlScalarText` for yaml.v3's quoting) and the log's lines (`GoLogLine`,
  `GduLogText`). Whatever `GduYamlScalarText` writes, the reader must read back (ADR-0279).
- No `[GeneratedRegex]` here: its generated code counts against the coverage and CRAP gates.
  Scan by hand (`GduRfc3339`, `GduYamlFloat`, `GduYamlTimestamp`).
- Messages carry no `Error: ` or `gdu: ` prefix the caller adds, except `ConfigMessages`, which are
  whole stderr lines as gdu prints them.
