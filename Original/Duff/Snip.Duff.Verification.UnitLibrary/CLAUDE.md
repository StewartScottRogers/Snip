# Snip.Duff.Verification.UnitLibrary

Content verification by digest or byte comparison, and the result report. Part of the duff port behind `snip duplicates`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## What is here

- `ByteComparisonClusterSplitter`: `-t`, splitting a candidate cluster into byte-identical clusters (duff 0.5.2 `process_clusters`, `compare_files`, `compare_file_contents`).
- `ClusterHeader`: the `-f` defaults and escapes (`print_cluster_header`, `cluster_header_uses_digest`).
- `ClusterReport` with `ClusterReportOptions`: one cluster's lines, `-e` and `-0` (`report_cluster`, `get_field_terminator`).
- `ControlCharacterText`: the control characters of a name as `\x1B`, a byte 80 to 9F too, for a terminal only (ADR-0415, ADR-0467); `ClusterReportOptions.ShowControlsAsText`
  asks for it. Never the header. The header and the paths are written with `ClusterReportOptions.WriteText`.
- `DuffFile`: this part's own file record, so it does not wait on Grouping (ADR-0038).

Files are opened through a `Func<string, Stream>` seam; never the real disk in this library. Each output text's unit test cites the 0.5.2 source line it comes from.
