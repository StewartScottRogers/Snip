# Snip.Jq.Json.UnitLibrary

jq's value model, its JSON text reader and its writer. Part of the jq port behind `snip json`; ADR-0081 says why it is its own library. It references nothing but the base class library.

Follow the root CLAUDE.md and `Original/Jq/Snip.Jq.UnitLibrary/CLAUDE.md` (licence and attribution). Keep this project's own rules here, at most 8,192 characters.

## Layout

- `Values/`: `JqValue` and its kinds. A `JqNumber` read from JSON text keeps its literal in decNumber's canonical form (`1.000`, `1E+1000`, `-0`) beside its double; a computed number, `NaN` and an infinity have no literal. `JqObject` keeps insertion order, and a repeated key keeps its first position with the last value. `JqUtf8` decodes bytes to text the way jq's `jvp_utf8_next` does (one U+FFFD per bad sequence).
  An array and an object never change: `JqArray.With` and `JqObject.With` give a changed one, and `JqArray.Concat` and `JqObject.WithMembersOf` a joined one (`+`, and `*` on objects), which from 32 elements or keys shares what did not change (`System.Collections.Immutable`), so updating every member is not quadratic (ADR-0478). Change one only through them; never copy it whole per member.
- `Reading/`: `JqJsonParser` is a translation of jq-1.8.2's `src/jv_parse.c`: values, `--seq`, `--stream`, `--stream-errors` and every parse error message, with columns counted in bytes. `JqInputReader` is `jq_util_input_next_input` from `src/util.c`: `-R`, `-s` and the two together. `JqInputPieces` cuts an input into the pieces jq reads it in (measured: a line, or 4091 bytes and the rest of a cut UTF-8 character), which decides the line a value is counted on. `JqTextModeInput` is what the Windows build's text-mode input does to bytes before jq sees them (CR LF becomes LF, Ctrl-Z ends the input); jq opens input files in text mode always and standard input unless `-b`. The wiring applies it on Windows only.
- `Writing/`: `JqValueDumper` is `jv_dump_term` from `src/jv_print.c` (pretty, `--indent`, `--tab`, `-a`, `-S`, `-C`, `<skipped: too deep>` past 10,000 levels) with its own stack instead of recursion; `JqNumberText` and `JqStringText` write numbers and strings; `JqColours` is the palette and `JQ_COLORS`; `JqResultWriter` is the output step of `main.c` (`-r`, `-j`, `--raw-output0`, `--seq`). They give LF; `JqTextModeOutput` is the Windows build's text-mode standard output (LF becomes CR LF), which the wiring applies on Windows unless `-b` (ADR-0105).

## Rules

- The pinned jq-1.8.2 binary decides every message, line and column (ADR-0002). Measure before pinning a new one.
- Number literals are canonicalised from decNumber's measured behaviour, never from decNumber's source (bundled third-party code, not translated).
