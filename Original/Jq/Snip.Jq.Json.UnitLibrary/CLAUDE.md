# Snip.Jq.Json.UnitLibrary

jq's value model and its JSON text reader (and, from BL-211, its writer). Part of the jq port behind `snip json`; ADR-0081 says why it is its own library. It references nothing but the base class library.

Follow the root CLAUDE.md and `Original/Jq/Snip.Jq.UnitLibrary/CLAUDE.md` (licence and attribution). Keep this project's own rules here, at most 8,192 characters.

## Layout

- `Values/`: `JqValue` and its kinds. A `JqNumber` read from JSON text keeps its literal in decNumber's canonical form (`1.000`, `1E+1000`, `-0`) beside its double; a computed number, `NaN` and an infinity have no literal. `JqObject` keeps insertion order, and a repeated key keeps its first position with the last value. `JqUtf8` decodes bytes to text the way jq's `jvp_utf8_next` does (one U+FFFD per bad sequence).
- `Reading/`: `JqJsonParser` is a translation of jq-1.8.2's `src/jv_parse.c`: values, `--seq`, `--stream`, `--stream-errors` and every parse error message, with columns counted in bytes. `JqInputReader` is `jq_util_input_next_input` from `src/util.c`: `-R`, `-s` and the two together. `JqTextModeInput` is what the Windows build's text-mode input does to bytes before jq sees them (CR LF becomes LF, Ctrl-Z ends the input); jq opens input files in text mode always and standard input unless `-b`. The wiring applies it on Windows only.

## Rules

- The pinned jq-1.8.2 binary decides every message, line and column (ADR-0002). Measure before pinning a new one.
- Number literals are canonicalised from decNumber's measured behaviour, never from decNumber's source (bundled third-party code, not translated).
