# ADR-0279: snip disk writes gdu's config file and log, and says (set) where gdu prints a memory address

- Status: Accepted
- Date: 2026-12-23
- Decided by Claude under Stewart's delegation (BL-285)

## Context

gdu 6.0.0's `--write-config` writes the options in force to its YAML config file, and `--log-file` writes Go `slog` text
lines. Both were measured with the pinned binary on Windows, and its MIT source was read. BL-285 expected the log's
"runtime" lines to hold facts of the Go runtime. They do not: `runtime flags` prints gdu's options, `settings` what they come
to, and `max cores` the smaller of `-m` and the processor count, which snip knows. Only two values are Go's own: with an
ignore pattern or a time filter, `settings` prints that object's memory address, different on every run.

## Decision

- **Order as gdu's.** The config file is written, then the log is opened, then everything else runs. So `--write-config -v`
  writes, `--write-config` and `-l` on one file leave the log there, and `-h` or an unknown flag writes nothing.
- **`(set)` for an address.** snip prints `IgnoreDirPattern:(set)` and `TimeFilter:(set)`, and gdu's own `<nil>` when there is
  none. An invented address would look like a fact.
- **What is saved, as gdu.** The settings that differ from the defaults and the system file, with every key the user's file
  holds, in gdu's order. The options about one run (`-f`, `-o`, `--output-attrs`, `-r`, `--db`, the time and size filters)
  are saved only when the file already has them; `--log-file` is saved. Comments and unknown settings are lost, and a file that
  does not parse is replaced.
- **Text is quoted by yaml.v3's rules, with two exceptions.** A text with a line break is a double-quoted `"a\nb"`, where gdu
  writes a block scalar, and `<<` is quoted, where gdu writes a `!!merge` tag. snip's reader reads neither of gdu's forms
  (ADR-0123), gdu reads both of snip's, and a config file snip writes must be one snip can read.
- **Reading follows what writing showed.** A null keeps a bool, number or string as it was and empties a list; the `cleanup:`
  rules are checked; repeated keys and yaml.v3's escapes are read as gdu does.
- **Both ask `SideEffectGate` just before opening the file** (ADR-0213), so the MCP server refuses them, also when the user's
  own config file names the log. `-l -` and the default `/dev/null` write no file and work.
- **A log that stops taking lines stops nothing.** As in gdu, a full disk loses the lines and not the listing.
- **Lines not written.** gdu also logs archives, git-annex keys, the database and the terminal UI's actions. snip does not
  yet, and `snip --ai-help` says so.

## Consequences

The differential tests compare the config file byte for byte and the log with times and addresses replaced. The order of the
lines a parallel scan logs is not fixed in gdu either, so they are compared sorted.
