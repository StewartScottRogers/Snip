# Snip.Miller.Formats.UnitLibrary

Record readers and writers: CSV, TSV, JSON, NIDX, DKVP, XTAB, PPRINT (fixed-width input too), box, Markdown, and `gen`, which generates records (input only). Part of the Miller port behind `snip data`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Adding a format (ADR-0233)

A format still to port has a folder with a `<Format>ReaderRegistration` and a `<Format>WriterRegistration` whose `Make` function is `null`. To port it, add its reader and writer to that folder and fill in the function: the catalogues take the ported and the unported names from the registrations.

