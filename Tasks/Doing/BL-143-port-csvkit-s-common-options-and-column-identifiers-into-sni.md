---
id: BL-143
title: Port csvkit's common options and column identifiers into Snip.Csvkit.Arguments
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-140, BL-142]
touches: [Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/Common, Original/Csvkit/Snip.Csvkit.Arguments.UnitTests/Common]
requirement: none
created: 2026-12-17
completed:
---
# BL-143 — Port csvkit's common options and column identifiers into Snip.Csvkit.Arguments

## Goal

Snip.Csvkit.Arguments gives every csvkit tool the CSVKitUtility base: the common options with override_flags, the reader and writer dialect built from them, -K line skipping, -n column listing, column identifiers and the exception handler's messages and exit 1.

## Context

Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per csvkit tool). Inventory: Documentation/Product/Upstreams/Csvkit.md. csvkit and agate are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source with a unit test citing the source line. Filed by BL-025. Covers csvkit/cli.py (_init_common_parser, _extract_csv_reader_kwargs, _extract_csv_writer_kwargs, _install_exception_handler, skip_lines, print_column_names, get_rows_and_column_names_and_column_ids, match_column_identifier, parse_column_identifiers, make_default_headers, additional_input_expected, _expand_args on Windows) and csvkit/exceptions.py. Builds on BL-142's parser and BL-140's dialect types; lands in the Common/ folders only.

## Acceptance criteria

- [ ] Unit tests pin each common option's parsing and the override_flags that remove it.
- [ ] Unit tests pin parse_column_identifiers for names, 1-based and --zero indices, ranges, -C exclusion and the ColumnIdentifierError text for an unknown name and an out-of-range index.
- [ ] Unit tests pin the exception handler's '<Type>: <message>' line, the UnicodeDecodeError message naming the encoding, and exit 1; and '%3i: %s' -n listing with and without --zero.
- [ ] Unit tests pin --add-bom, -l/--linenumbers and -K/--skip-lines.
- [ ] Snip.Csvkit.Arguments.UnitLibrary meets the coverage and complexity gates.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 5551bbb6 a1b1844a 9f6e8cd9 66449b94 a7d6ebd3.
