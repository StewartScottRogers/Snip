# Snip.Duff.Grouping.UnitLibrary

Candidate grouping by size and sampled content before full comparison. Part of the duff port behind `snip duplicates`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## What it does

A translation of duff 0.5.2's `process_file` and `process_clusters` (`src/duffdriver.c`) and `compare_files` with its sample, digest and byte-compare helpers (`src/dufffile.c`). The duff licence notice in `Original/Duff/Snip.Duff.UnitLibrary/CLAUDE.md` applies; each translated file says it is an altered port in its header.

- `DuffCandidateGrouper.GroupClusters` takes `DuffFileEntry` values (path, size, optional `DuffFileIdentity` device and inode) in the order duff met them and yields `DuffCluster` values lazily, comparing files as clusters are enumerated.
- Order: buckets by `size & 1023` (`HASH_BITS` 10), then by each cluster's first file's position; files in a cluster in the order met.
- `DuffGroupingOptions`: `-z` `IgnoreEmpty`, `-p` `Physical`, `-t` `Thorough`, `-l` `SampleLimit`, `-d` `DigestAlgorithm`, and `IncludeDigest` for a header with `%d`.
- Contents are read only through `IDuffFileContents`; a failed read goes to the `Action<DuffReadFailure>` the caller passes (duff's warning, unless `-q`), and the file is left out. Turning the exception into duff's `strerror` text is the command's job.
- One known simplification: duff re-reads a cluster's first file's sample after reporting it (its status is overwritten with `REPORTED`); this port keeps the sample, which changes only how often a file is read.
