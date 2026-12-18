# ADR-0123: gdu's config file is read by a hand-built YAML subset that gives yaml.v3's errors

- Status: Accepted
- Date: 2026-12-18
- Decided by Claude under Stewart's delegation (BL-082)

## Context

gdu 6.0.0 reads `--config-file` (else `~/.config/gdu/gdu.yaml`, else `~/.gdu.yaml`) with
gopkg.in/yaml.v3 into `app.Flags` before it parses the command line, and prints
`gdu: ignoring the config file: <path>: <yaml.v3 error>` when the file does not read, or
`gdu: <path>: ignoring unknown settings: key (line N), ...` for keys it does not know. The BCL
has no YAML reader and Snip takes no package, so `Snip.Gdu.Options` reads the YAML itself.

## Decision

`GduYamlReader` reads the YAML a gdu config file needs, line by line: block mappings and
sequences by indentation, a plain value folded over deeper lines that hold no key (`a: 1` then
`  - b` is `1 - b`), flow sequences and mappings on one line (`GduYamlFlowReader`, nested, a
trailing comma allowed, `[a: b]` a one-entry mapping), single- and double-quoted scalars and `#`
comments. `GduYamlDecoder` resolves plain scalars as yaml.v3 does - null, the YAML 1.2 bools,
`!!timestamp` (Go's `time.Parse` with `2006-1-2T15:4:5.999999999Z07:00`, its lower-case `t`
form, `2006-1-2 15:4:5.999999999` and `2006-1-2`), `!!int` (signed or unsigned, base prefixes,
underscores), `!!float` - and decodes into Go's types with yaml.v3's rules: YAML 1.1's
`yes`/`on`/`y` into a bool, a float no greater than 2^63 into an int truncated (`1.5` is 1, and
anything at 2^63 or below the int range is the smallest int, as amd64's conversion gives), and
yaml.v3's `cannot unmarshal !!tag `value` into type` text for the rest.

A syntax error is `GduYamlSyntaxException`, carrying yaml.v3's problem text, whether the scanner
or the parser found it, and the context's and the problem's lines. yaml.v3 prints `line N:` from
the context's 0-based mark, or the problem's when the context is on the first line, adds one for a
scanner error, and prints no line at all when the mark is on the first line; `Describe` applies
that rule. Every error text and line the unit tests pin was measured from gdu 6.0.0 reading the
same file.

The config messages are collected, not printed: `GduCommandLineResult.ConfigMessages` holds the
whole stderr lines, and the caller prints them once the command line parsed, as gdu does in its
`runE` (measured: `gdu --help` prints none).

## Consequences

Config files of the shape gdu documents read as gdu reads them. Outside the subset Snip differs
from gdu: a quoted or flow scalar that runs over several lines, a flow collection as a block
mapping's key (`[a]: 1` is a type error in gdu, a syntax error here), anchors, aliases, tags,
block scalars (`|`, `>`) and more than one document. A file that uses them is rare for gdu's
flat settings; a difference found later is fixed in the reader under its own task.
