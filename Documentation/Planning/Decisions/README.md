# Architecture Decision Records

One file per decision, named `ADR-NNNN-short-slug.md`. Numbers are assigned in order and never reused.

An ADR is immutable once **Accepted**. A decision that changes does not get edited: a new ADR
supersedes it, and the old one is marked `Superseded by ADR-NNNN`.

Write one when a choice is expensive to reverse, when a reasonable person would have chosen
differently, or when the reasoning would otherwise be lost. This index is `merge=union`: add your row
as one line.

## Index

| ADR | Title | Status | Date |
| --- | --- | --- | --- |
| [0001](ADR-0001-adopt-slnx-and-curl-layout.md) | Adopt the `.slnx` solution format and Curl's repository layout | Accepted | 2026-12-16 |
| [0002](ADR-0002-upstream-exact-options.md) | Each subcommand takes its upstream's exact options and output | Accepted | 2026-12-16 |
| [0003](ADR-0003-licences-first.md) | Confirm every upstream licence before reading its source | Accepted | 2026-12-16 |
| [0004](ADR-0004-upstream-isolation.md) | One upstream never references another | Accepted | 2026-12-16 |
| [0005](ADR-0005-vertical-slice-first.md) | Prove one vertical slice before fanning out | Accepted | 2026-12-16 |
| [0006](ADR-0006-mcp-protocol-rules.md) | Write the MCP protocol by hand, and how it treats each message | Accepted | 2026-12-16 |
| [0007](ADR-0007-mcp-tool-mapping.md) | How a Snip command becomes an MCP tool | Accepted | 2026-12-16 |
| [0008](ADR-0008-differential-harness-runs-child-processes.md) | The differential harness runs both programs as child processes on fresh fixtures | Accepted | 2026-12-16 |
| [0009](ADR-0009-match-globs-with-a-hand-built-automaton.md) | Match globs on UTF-8 bytes with a hand-built automaton | Accepted | 2026-12-16 |
| [0010](ADR-0010-snip-mcp-host.md) | How the snip-mcp host is wired | Accepted | 2026-12-16 |
| [0011](ADR-0011-ignore-rules-by-kind-then-nesting.md) | Apply ignore files by kind, then by nesting | Accepted | 2026-12-16 |
| [0012](ADR-0012-unclosed-class-is-literal-in-ignore-files.md) | An unclosed character class is literal in ignore files only | Accepted | 2026-12-16 |
| [0013](ADR-0013-global-excludes-file-as-ripgrep-finds-it.md) | Find git's global excludes file as ripgrep does, not as git does | Accepted | 2026-12-16 |
| [0014](ADR-0014-walk-trees-in-steps-over-a-seam.md) | Walk trees in shared steps, and identify files with a native call | Accepted | 2026-12-16 |
| [0015](ADR-0015-download-pinned-upstream-binaries.md) | Download the pinned upstream binaries from their GitHub releases | Accepted | 2026-12-16 |
| [0016](ADR-0016-fd-option-parser-scope-and-errors.md) | fd option parser: the ported slice, clap's errors, and unported options | Accepted | 2026-12-16 |
| [0017](ADR-0017-fd-output-formats-walk-paths-by-explicit-separator.md) | fd's output formats walk paths with an explicit native separator | Accepted | 2026-12-16 |
| [0018](ADR-0018-fd-filters-over-a-filter-entry.md) | fd's entry filters judge a described entry, with regular expressions on the non-backtracking engine | Accepted | 2026-12-16 |
| [0019](ADR-0019-fd-owner-filter-names-through-libc.md) | fd's owner filter resolves names through the C library behind a lookup seam | Accepted | 2026-12-16 |
| [0020](ADR-0020-fd-colours-from-ls-colors-and-fds-own-table.md) | fd's colours come from LS_COLORS or fd's own table, as fd 10.5.2 prints them | Accepted | 2026-12-16 |
| [0021](ADR-0021-snip-output-shared-writers-colour-and-path-display.md) | Snip.Output writes JSON lines through Utf8JsonWriter, decides colour from injected environment and terminal checks, and shows paths by fd's rules | Accepted | 2026-12-16 |
| [0022](ADR-0022-fd-exec-placeholders-exit-codes-and-launcher-seam.md) | fd --exec and --exec-batch: placeholders, exit rule and launcher seam | Accepted | 2026-12-16 |
| [0023](ADR-0023-snip-ai-help-categories-from-each-command.md) | snip --ai-help lists categories and takes each command's text from its ISnipCommand | Accepted | 2026-12-16 |
| [0024](ADR-0024-snip-find-walks-in-name-order-and-shows-roots-as-fd.md) | snip find walks one thread in name order and shows search roots as fd 10.5.2 does | Accepted | 2026-12-17 |
| [0025](ADR-0025-fd-exec-real-processes-output-buffering-and-batch-limit.md) | fd --exec commands run as real processes, parallel -x output is written whole, and -X batches split at fd's measured command-line limit | Accepted | 2026-12-17 |
| [0026](ADR-0026-snip-find-prints-fds-regex-parse-errors.md) | snip find prints fd 10.5.2's regex parse error text | Accepted | 2026-12-17 |
| [0027](ADR-0027-fd-exec-batch-batch-size-and-threads-options.md) | fd --exec-batch, --batch-size and --threads parse as fd 10.5.2 clap rules do | Accepted | 2026-12-17 |
| [0028](ADR-0028-fd-owner-option-parsed-by-clap-and-read-through-lstat.md) | fd's -o/--owner is parsed at the command line and owner ids are read through the runtime's lstat shim | Accepted | 2026-12-17 |
| [0029](ADR-0029-snip-find-maps-every-regex-error-kind-to-fds-text.md) | snip find maps every regex error kind fd also raises to fd's text | Accepted | 2026-12-17 |
| [0030](ADR-0030-snip-find-wires-exec-through-the-hosts-writers.md) | snip find runs -x/-X after the walk with fd's paths and decodes command output onto the host's writers | Accepted | 2026-12-17 |
| [0031](ADR-0031-snip-find-translates-the-regex-crates-syntax-to-dotnets.md) | snip find translates the regex crate's syntax to .NET's, raising fd's errors for what fd refuses | Accepted | 2026-12-17 |
| [0032](ADR-0032-duff-oracle-is-its-source-tag-until-a-binary-exists.md) | duff's oracle is its 0.5.2 source tag until a binary built from it exists | Accepted | 2026-12-17 |
| [0033](ADR-0033-ripgrep-printer-takes-resolved-options-and-searched-line-records.md) | ripgrep's printer takes resolved options and its own searched-line records | Accepted | 2026-12-17 |
| [0034](ADR-0034-snip-search-reads-pcre2-patterns-with-dotnets-regex.md) | snip search reads -P (PCRE2) patterns with .NET's regular expressions, mapping the measured errors to PCRE2's text | Accepted | 2026-12-17 |
| [0035](ADR-0035-ripgrep-json-printer-writes-serde-json-bytes-by-hand.md) | ripgrep's --json printer writes serde_json's bytes by hand, in rg's key order | Accepted | 2026-12-17 |
| [0036](ADR-0036-ripgrep-flags-parse-into-one-settings-record-with-raw-part-values.md) | ripgrep's flags parse into one immutable settings record, keeping part-specific values raw | Accepted | 2026-12-17 |
| [0037](ADR-0037-ripgrep-searcher-reads-in-64-kib-buffers-and-transcodes-with-net-encodings.md) | ripgrep's searcher reads in 64 KiB buffers and transcodes with .NET's encodings | Accepted | 2026-12-17 |
| [0038](ADR-0038-duff-verification-takes-its-own-file-record-and-an-opener-seam.md) | duff's verification and report take their own file record and a file-opener seam | Accepted | 2026-12-17 |
| [0039](ADR-0039-ripgrep-pre-and-search-zip-run-behind-a-child-process-seam.md) | ripgrep's --pre and -z run behind a child process seam in Snip.Ripgrep.Searcher | Accepted | 2026-12-17 |
| [0040](ADR-0040-fzf-options-parse-into-one-record-with-injected-default-options-seams.md) | fzf's options parse into one record, with the default options read through injected seams | Accepted | 2026-12-17 |
| [0041](ADR-0041-fzf-match-algorithms-take-whole-texts-and-return-range-positions.md) | fzf's match algorithms scan the whole text and return range positions for contiguous matches | Accepted | 2026-12-17 |
| [0042](ADR-0042-duff-command-parses-like-glibc-getopt-and-reads-the-disk-through-its-own-seam.md) | snip duplicates parses like glibc getopt and reads the disk through its own seam | Accepted | 2026-12-17 |
| [0043](ADR-0043-gdu-scanner-tree-model-file-system-seam-and-filter-seam.md) | gdu's scanner builds its own tree model behind a file-system seam and a filter seam | Accepted | 2026-12-17 |
| [0044](ADR-0044-bat-port-scope-and-bundled-asset-licences.md) | The bat port starts with output not to a terminal, and takes bat's bundled syntaxes and themes one licence at a time | Accepted | 2026-12-17 |
| [0045](ADR-0045-eza-metadata-is-pure-formatting-over-a-facts-record.md) | eza's entry metadata is pure formatting over a facts record | Accepted | 2026-12-17 |
| [0046](ADR-0046-fzf-query-parses-into-term-sets-and-splits-fields-as-fzf.md) | fzf's query parses into term sets and splits --nth fields as fzf does | Accepted | 2026-12-17 |
| [0047](ADR-0047-eza-options-follow-clap-as-measured-with-raw-values-and-an-injected-environment.md) | eza's options follow its parser as measured, keep values as given and read the environment through an injected lookup | Accepted | 2026-12-17 |
| [0048](ADR-0048-bat-bundled-asset-licences-are-read-from-licence-files-and-readmes-and-in-tree-files-follow-their-source.md) | bat's bundled asset licences are read from licence files and READMEs, and in-tree files follow their source | Accepted | 2026-12-17 |
| [0049](ADR-0049-fzf-filter-ranks-by-the-backtraced-match-and-reads-whole-input.md) | fzf's filter ranks by the backtraced match and reads the whole input first | Accepted | 2026-12-17 |
| [0050](ADR-0050-bat-decorations-are-a-per-input-printer-over-measured-layout.md) | bat's decorations are a per-input printer over measured layout | Accepted | 2026-12-17 |
| [0051](ADR-0051-bat-syntax-definitions-read-by-a-hand-written-yaml-subset-and-oniguruma-translator.md) | bat's syntax definitions are read by a hand-written YAML subset reader and an Oniguruma-to-.NET pattern translator | Accepted | 2026-12-17 |
| [0052](ADR-0052-bat-8-bit-colour-is-an-independent-approximation-of-ansi-colours.md) | bat's 8-bit colour is an independent approximation, because the ansi_colours crate bat uses is LGPL | Accepted | 2026-12-17 |
| [0053](ADR-0053-gdu-scan-filters-are-one-iscanfilter-each-composed-by-all-of.md) | gdu's scan filters are one IScanFilter each, composed by an all-of filter | Accepted | 2026-12-17 |
| [0054](ADR-0054-eza-colours-are-a-key-to-style-table-written-with-ezas-infix-escapes.md) | eza's colours are a key-to-style table written with eza's infix escapes | Accepted | 2026-12-17 |
| [0055](ADR-0055-eza-grid-fits-the-most-columns-and-one-line-only-at-the-widest-cell.md) | eza's grid fits the most columns, and one line only when the widest cell fits every slot | Accepted | 2026-12-17 |
| [0056](ADR-0056-bat-themes-are-embedded-as-bats-build-leaves-them.md) | bat's themes are embedded as bat's build leaves them, and chosen with no terminal to ask | Accepted | 2026-12-17 |
| [0057](ADR-0057-eza-sorting-is-a-stable-sort-and-filter-over-entry-records.md) | eza's sorting and filtering are a stable sort and a filter over entry records | Accepted | 2026-12-17 |
| [0058](ADR-0058-gdu-text-listing-formats-plain-lines-with-go-tie-to-even-rounding.md) | gdu's text listing formats plain lines, rounding one decimal as Go does | Accepted | 2026-12-17 |
| [0059](ADR-0059-eza-git-status-is-computed-by-hand-and-aggregated-by-a-measured-rank.md) | eza's --git status is computed by hand from HEAD, the index and the working tree, and directories take a measured rank | Accepted | 2026-12-17 |
| [0060](ADR-0060-bat-options-are-a-hand-written-clap-model-measured-against-bat.md) | bat's options are a hand-written model of clap, measured against bat 0.27.0 | Accepted | 2026-12-17 |
| [0061](ADR-0061-eza-colour-variables-overlay-keys-and-name-globs-as-measured.md) | eza's colour variables overlay keys and name globs as measured | Accepted | 2026-12-17 |
| [0062](ADR-0062-bat-highlighting-is-a-translation-of-syntects-parse-state-over-linked-contexts.md) | bat's highlighting is a translation of syntect's parse state over linked contexts | Accepted | 2026-12-17 |
| [0063](ADR-0063-bat-content-is-translated-over-decoded-text-with-two-line-pipelines.md) | bat's content handling is translated over decoded text, as two line pipelines | Accepted | 2026-12-17 |
| [0064](ADR-0064-eza-entry-metadata-is-read-through-filesysteminfo-and-lstat.md) | eza's entry metadata is read through FileSystemInfo on Windows and lstat on Linux and macOS | Accepted | 2026-12-17 |
| [0065](ADR-0065-eza-git-repos-reads-a-repository-top-by-hand-and-colours-main-and-master-green.md) | eza's --git-repos reads a repository's top by hand and colours main and master green | Accepted | 2026-12-17 |
| [0066](ADR-0066-csvkits-oracle-is-its-2-2-0-source-with-agate-1-14-2-and-cpython-3-14.md) | csvkit's oracle is its 2.2.0 source, with agate 1.14.2 and CPython 3.14 | Accepted | 2026-12-17 |
| [0067](ADR-0067-snip-csv-takes-the-csvkit-tool-name-as-its-first-operand.md) | snip csv takes the csvkit tool name as its first operand | Accepted | 2026-12-17 |
| [0068](ADR-0068-eza-color-scale-shades-in-oklab-as-measured.md) | eza's --color-scale shades in Oklab as measured | Accepted | 2026-12-17 |
| [0069](ADR-0069-bat-syntax-assets-are-imported-byte-for-byte-and-embedded-under-their-paths.md) | bat's syntax assets are imported byte for byte and embedded under their paths | Accepted | 2026-12-17 |
| [0070](ADR-0070-bat-change-markers-read-the-git-index-and-objects-by-hand.md) | bat's change markers read the Git index and objects by hand and diff as xdiff does | Accepted | 2026-12-17 |
| [0071](ADR-0071-eza-entry-names-are-rendered-as-measured.md) | eza's entry names (icons, classify, quoting, hyperlinks, absolute paths) are rendered as measured | Accepted | 2026-12-17 |
| [0072](ADR-0072-gdu-json-export-and-import-use-a-hand-built-go-compatible-json-reader.md) | gdu's JSON export and import use a hand-built reader and writer that match Go's bytes and messages | Accepted | 2026-12-17 |
| [0073](ADR-0073-gdu-filters-tell-the-scanner-whether-files-are-filtered.md) | gdu's filters tell the scanner whether files are filtered and whether file-less directories are hidden | Accepted | 2026-12-17 |
| [0074](ADR-0074-eza-tree-and-recurse-walk-one-argument-over-a-directory-source.md) | eza's --tree and --recurse walk one argument over a directory source | Accepted | 2026-12-17 |
| [0075](ADR-0075-miller-parts-share-one-records-library.md) | Miller's parts share one records library, Snip.Miller.Records | Accepted | 2026-12-17 |
| [0076](ADR-0076-eza-long-and-grid-details-layouts-follow-measured-widths.md) | eza's long and grid-details layouts follow the measured widths | Accepted | 2026-12-17 |
| [0077](ADR-0077-csvkits-argparse-port-pins-cpython-3-14-11.md) | csvkit's argparse port pins CPython 3.14.11 and ports only what csvkit's parsers use | Accepted | 2026-12-17 |
| [0078](ADR-0078-ripgrep-no-unicode-folds-case-for-ascii-letters-only.md) | ripgrep's --no-unicode folds case for ASCII letters only | Accepted | 2026-12-17 |
| [0079](ADR-0079-agates-csv-is-ported-from-cpythons-csv-source-under-the-psf-licence.md) | agate's CSV layer is ported from CPython's csv source under the PSF licence | Accepted | 2026-12-17 |
| [0080](ADR-0080-ripgrep-decodes-four-whatwg-single-byte-encodings-from-measured-tables.md) | ripgrep's searcher decodes the four WHATWG single-byte encodings .NET lacks from tables measured from rg | Accepted | 2026-12-17 |
| [0081](ADR-0081-jq-part-libraries-share-one-value-model-in-snip-jq-json.md) | jq's part libraries share one value model in Snip.Jq.Json | Accepted | 2026-12-17 |
| [0082](ADR-0082-eza-renderer-composes-the-render-parts-and-paints-long-cells-as-measured.md) | eza's renderer composes the render parts and paints the long view's cells as measured | Accepted | 2026-12-17 |
| [0083](ADR-0083-csvkits-common-options-are-ported-from-cli-py-with-python-exception-names.md) | csvkit's common options are ported from cli.py, with Python's exception names and CPython 3.14's quoting choices | Accepted | 2026-12-17 |
| [0084](ADR-0084-miller-dsl-functions-contract-name-table-and-seams.md) | Miller's DSL functions share one contract, a measured name table and injected seams | Accepted | 2026-12-17 |
| [0085](ADR-0085-miller-dsl-parser-builds-millers-own-ast-shape.md) | Miller's DSL parser builds Miller's own AST shape, by recursive descent | Accepted | 2026-12-17 |
| [0086](ADR-0086-agates-data-types-port-pythons-decimal-and-datetime-and-pin-babel-2-19-0.md) | agate's data types port Python's decimal and datetime by hand and pin Babel 2.19.0 | Accepted | 2026-12-17 |
| [0087](ADR-0087-bat-02-extra-syntaxes-are-imported-per-repository-with-their-licences.md) | bat's 02_Extra syntaxes are imported per repository with their licences | Accepted | 2026-12-17 |
| [0088](ADR-0088-miller-formats-read-text-and-split-separators-as-measured.md) | Miller's formats read and write text through two seams and split separators as mlr 6.24.0 does | Accepted | 2026-12-17 |
| [0089](ADR-0089-jq-json-reader-translates-jv-parse-c-and-leaves-out-its-unreachable-checks.md) | jq's JSON reader translates jv_parse.c and leaves out its unreachable checks | Accepted | 2026-12-17 |
| [0090](ADR-0090-agates-timedelta-ports-pytimeparse-1-1-10.md) | agate's TimeDelta ports pytimeparse 1.1.10's parse | Accepted | 2026-12-17 |
| [0091](ADR-0091-csvkit-tools-open-their-input-in-snip-csvkit-arguments-input.md) | csvkit tools open their input in Snip.Csvkit.Arguments' Input layer | Accepted | 2026-12-17 |
| [0092](ADR-0092-agates-date-parsing-ports-parsedatetime-2-6-under-apache-2-0.md) | agate's date parsing ports parsedatetime 2.6, under Apache-2.0 | Accepted | 2026-12-17 |
| [0093](ADR-0093-miller-arithmetic-functions-are-ported-as-disposition-tables.md) | Miller's arithmetic functions are ported as its own disposition tables | Accepted | 2026-12-17 |
| [0094](ADR-0094-agates-iso-datetime-fallback-ports-isodate-0-7-2.md) | agate's ISO datetime fallback ports isodate 0.7.2 under its BSD-3-Clause licence | Accepted | 2026-12-17 |
| [0095](ADR-0095-miller-utc-time-functions-use-hand-built-calendar-formatter-and-parser.md) | Miller's UTC time functions use a hand-built calendar, formatter and parser | Accepted | 2026-12-17 |
| [0096](ADR-0096-agates-strptime-ports-cpythons-strptime-in-the-c-locale-with-a-utc-clock.md) | agate's strptime ports CPython's _strptime in the C locale with a UTC clock | Accepted | 2026-12-17 |
| [0097](ADR-0097-jq-parser-runs-jqs-own-bison-tables.md) | jq's parser runs jq-1.8.2's own bison tables | Superseded by ADR-0272 (parser and tables) | 2026-12-17 |
| [0098](ADR-0098-miller-system-functions-answer-through-seams-and-give-error-where-go-panics.md) | Miller's system functions answer through seams and give (error) where Go panics | Accepted | 2026-12-17 |
| [0099](ADR-0099-miller-json-reader-and-writer-follow-measured-mlr.md) | Miller's JSON and JSON Lines readers and writers follow mlr 6.24.0 as measured | Accepted | 2026-12-17 |
| [0100](ADR-0100-miller-boolean-functions-take-evaluated-operands-and-return-regex-captures.md) | Miller's boolean functions take evaluated operands and return regex captures | Accepted | 2026-12-17 |
| [0101](ADR-0101-parsedatetime-s-feedparser-dates-keep-python-ints-and-c-int-fields.md) | parsedatetime's feedparser dates read Python ints and give C-int struct times | Accepted | 2026-12-17 |
| [0102](ADR-0102-miller-collections-functions-carry-their-own-json-codec-and-a-null-value.md) | Miller's collections functions carry their own JSON codec, and MillerValue gains JSON null | Accepted | 2026-12-17 |
| [0103](ADR-0103-miller-higher-order-functions-port-gos-pdqsort-and-stop-through-an-exception.md) | Miller's higher-order functions port Go's pdqsort and stop through an exception | Accepted | 2026-12-17 |
| [0104](ADR-0104-miller-type-assertions-throw-and-the-evaluator-adds-the-record-location.md) | Miller's type assertions throw, and the evaluator adds the record location | Accepted | 2026-12-17 |
| [0105](ADR-0105-jq-writer-writes-lf-and-keeps-its-own-stack.md) | jq's writer writes LF, leaves text mode to the wiring and keeps its own stack | Accepted | 2026-12-17 |
| [0106](ADR-0106-miller-math-functions-port-gos-math-where-the-bcl-differs.md) | Miller's math functions port Go's math where the BCL differs, and draw from an injected random source | Accepted | 2026-12-17 |
| [0107](ADR-0107-miller-fmtnum-ports-gos-fmt-verbs-by-hand.md) | Miller's fmtnum ports Go's fmt verbs by hand | Accepted | 2026-12-17 |
| [0108](ADR-0108-miller-stats-functions-reuse-millers-arithmetic-and-give-error-where-go-panics.md) | Miller's stats functions reuse Miller's arithmetic and give (error) where Go panics | Accepted | 2026-12-17 |
| [0109](ADR-0109-miller-options-parse-in-two-passes-through-injected-seams.md) | Miller's main flags parse in two passes through injected seams | Accepted | 2026-12-17 |
| [0110](ADR-0110-miller-local-time-functions-follow-gos-zone-rules-over-timezoneinfo.md) | Miller's local-time functions follow Go's zone rules over TimeZoneInfo | Accepted | 2026-12-17 |
| [0111](ADR-0111-miller-tsv-keeps-its-own-options-and-names-its-input.md) | Miller's TSV reader and writer keep their own options and name their input | Accepted | 2026-12-17 |
| [0112](ADR-0112-miller-xtab-follows-mlrs-stanza-reader-and-uniseg-display-width.md) | Miller's XTAB follows mlr's stanza reader and uniseg display width | Accepted | 2026-12-17 |
| [0113](ADR-0113-miller-csv-reader-ports-gos-encoding-csv.md) | Miller's CSV reader ports Go's encoding/csv, and CSV-lite never quotes | Accepted | 2026-12-17 |
| [0114](ADR-0114-miller-pprint-and-markdown-share-one-table-row-reader.md) | Miller's PPRINT and Markdown share one table row reader, and measure width as terminal columns | Accepted | 2026-12-17 |
| [0115](ADR-0115-miller-string-functions-follow-measured-mlr-where-snip-values-allow.md) | Miller's string functions follow measured mlr where snip's values allow | Accepted | 2026-12-17 |
| [0116](ADR-0116-jq-evaluator-runs-the-syntax-tree-as-lazy-generators.md) | jq's evaluator runs the syntax tree as lazy generators, with break as an error value | Accepted | 2026-12-17 |
| [0117](ADR-0117-miller-cbrt-and-acosh-use-ports-of-gos-math.md) | Miller's cbrt and acosh use ports of Go's math, not the BCL's | Accepted | 2026-12-17 |
| [0118](ADR-0118-parsedatetime-evalmodifier-reaches-parse-through-a-nested-parse-seam.md) | parsedatetime's _evalModifier reaches Calendar.parse through a nested-parse seam | Accepted | 2026-12-17 |
| [0119](ADR-0119-csvformat-answers-out-quoting-2-as-not-ported-until-agate-tables.md) | csvformat answers --out-quoting 2 as not ported until agate's tables are | Accepted | 2026-12-17 |
| [0120](ADR-0120-csvgrep-translates-python-re-patterns-to-dotnet.md) | csvgrep translates Python re patterns to .NET, raising CPython's errors | Accepted | 2026-12-17 |
| [0121](ADR-0121-miller-asin-acos-atan-atan2-and-atanh-use-ports-of-gos-math.md) | Miller's asin, acos, atan, atan2 and atanh use ports of Go's math, not the BCL's | Accepted | 2026-12-17 |
| [0122](ADR-0122-nuget-debugging-and-native-aot-design.md) | How Snip meets NuGet source debugging and Native AOT | Accepted | 2026-12-17 |
| [0123](ADR-0123-gdu-config-file-read-by-a-hand-built-yaml-subset.md) | gdu's config file is read by a hand-built YAML subset that gives yaml.v3's errors | Accepted | 2026-12-18 |
| [0124](ADR-0124-miller-basic-verbs-panics-regexes-and-sort-ties.md) | Miller's basic verbs answer Go panics with their first line, translate Go regexes to .NET, and sort ties stably past twelve groups | Accepted | 2026-12-18 |
| [0125](ADR-0125-miller-formats-are-chosen-by-name-from-two-catalogues.md) | Miller's readers and writers are chosen by format name from two catalogues | Accepted | 2026-12-18 |
| [0126](ADR-0126-miller-reshape-verbs-contract-and-known-differences.md) | Miller's reshape verbs parse in two steps and keep one field per name | Accepted | 2026-12-18 |
| [0130](ADR-0130-miller-mlrrc-information-flags-stop-the-run-and-verbs-stop-at-double-dash.md) | Miller's .mlrrc information flags stop the run, and every verb stops its flags at `--` | Accepted | 2026-12-18 |
| [0131](ADR-0131-jq-core-builtins-reach-the-host-through-a-process-host-and-halt-by-exception.md) | jq's core builtins reach the host through a process host, and halt by exception | Accepted | 2026-12-18 |
| [0132](ADR-0132-gdu-command-wiring-and-the-options-it-does-not-port-yet.md) | snip disk wires gdu's parts in gdu's order; the network and storage options answer not yet ported | Accepted | 2026-12-18 |
| [0133](ADR-0133-csvkit-tools-write-agates-python-warnings-with-a-package-relative-path.md) | csvkit tools write agate's Python warnings with a package-relative path | Accepted | 2026-12-18 |
| [0138](ADR-0138-miller-stats-verbs-contract-go-math-and-known-differences.md) | Miller's stats verbs register by name, stop by exception, use Go's own Exp and Log, and keep four known differences | Accepted | 2026-12-18 |
| [0127](ADR-0127-in2csv-warnings-and-unported-binary-formats.md) | in2csv writes agate's warnings with site-packages paths and refuses its binary formats until they are ported | Accepted | 2026-12-18 |
| [0134](ADR-0134-bat-command-wiring-without-colour-and-the-features-it-does-not-port-yet.md) | snip view wires bat's parts as its controller does, without colour; what it does not do yet answers not yet ported | Accepted | 2026-12-18 |
| [0139](ADR-0139-jq-builtin-jq-is-a-prelude-bound-only-where-its-calls-resolve.md) | jq's builtin.jq is a prelude, bound only where its calls resolve | Accepted | 2026-12-18 |
| [0140](ADR-0140-csvlook-writes-agates-warnings-and-models-its-input-from-source.md) | csvlook writes agate's warnings and models its input from source | Accepted | 2026-12-18 |
| [0141](ADR-0141-the-snip-console-reads-and-writes-redirected-streams-as-utf-8.md) | The snip console reads and writes redirected streams as UTF-8 | Accepted | 2026-12-18 |
| [0142](ADR-0142-gdu-scanner-reads-lstat-from-the-c-library-on-linux-and-macos.md) | gdu's scanner reads lstat from the C library on Linux and macOS | Accepted | 2026-12-18 |
| [0143](ADR-0143-jq-generators-run-on-a-heap-stack-driver-with-tail-calls.md) | jq's generators run on a heap-stack driver, with tail calls | Accepted | 2026-12-18 |
| [0144](ADR-0144-fzf-interactive-option-values-are-checked-by-translating-options-go.md) | fzf's interactive option values are checked by translating its options.go | Accepted | 2026-12-18 |
| [0145](ADR-0145-in2csv-reads-xlsx-and-dbf-by-hand-and-leaves-xls-for-later.md) | in2csv reads xlsx and dbf by hand, and leaves xls for later | Accepted | 2026-12-18 |
| [0146](ADR-0146-jq-modules-link-as-wrapper-definitions-through-a-file-seam.md) | jq modules link as wrapper definitions through a file seam | Accepted | 2026-12-18 |
| [0147](ADR-0147-jq-regexes-translate-oniguruma-perl-ng-into-dotnet.md) | jq's regexes translate Oniguruma's Perl_NG syntax into .NET | Accepted | 2026-12-18 |
| [0148](ADR-0148-gdu-terminal-listing-pads-painted-text-escapes-included.md) | gdu's terminal listing pads painted text, escapes included | Accepted | 2026-12-18 |
| [0149](ADR-0149-jq-math-builtins-call-the-platform-c-library-as-jq-does.md) | jq's math builtins call the platform C library, as jq does | Accepted | 2026-12-18 |
| [0150](ADR-0150-miller-dsl-evaluator-compiles-to-delegates-and-ports-put-and-filter-in-parts.md) | Miller's DSL evaluator compiles to delegates, and put and filter are ported in parts | Accepted | 2026-12-18 |
| [0151](ADR-0151-csvkit-tools-share-one-agate-table-in-snip-csvkit-agate.md) | csvkit tools share one agate Table in Snip.Csvkit.Agate | Accepted | 2026-12-18 |
| [0152](ADR-0152-jq-date-builtins-answer-as-the-windows-c-runtime-jq-was-measured-on.md) | jq's date builtins answer as the Windows C runtime jq was measured on | Accepted | 2026-12-18 |
| [0153](ADR-0153-csvsql-sql2csv-and-csvpy-are-ported-over-a-hand-built-sqlite-engine-and-csvpy-stops-at-the-shell.md) | csvsql and sql2csv run over a hand-built SQLite engine; csvpy stops where the Python shell would start | Accepted | 2026-12-18 |
| [0154](ADR-0154-gdu-ignore-patterns-are-parsed-as-go-re2-and-translated-to-dotnet.md) | gdu's ignore patterns are parsed as Go RE2 and translated to .NET | Accepted | 2026-12-18 |
| [0155](ADR-0155-fzf-man-prints-the-manual-page-source-and-never-runs-man.md) | snip fuzzy --man prints fzf's manual page source and never runs man | Accepted | 2026-12-18 |
| [0156](ADR-0156-gdu-show-symlink-target-keeps-each-listed-links-own-text.md) | gdu's --show-symlink-target keeps each listed link's own text | Accepted | 2026-12-18 |
| [0157](ADR-0157-csvsql-create-table-dialects-register-as-parts-of-one-partial-registry.md) | csvsql's CREATE TABLE dialects register themselves as parts of one partial registry | Accepted | 2026-12-18 |
| [0158](ADR-0158-fzf-shell-integration-options-print-fzfs-scripts-verbatim.md) | snip fuzzy --bash, --zsh, --fish and --nushell print fzf's scripts verbatim | Accepted | 2026-12-18 |
| [0159](ADR-0159-eza-symbolic-link-targets-are-split-and-painted-as-measured.md) | eza's symbolic link targets are split and painted as measured | Accepted | 2026-12-18 |
| [0160](ADR-0160-csvkit-sql-functions-register-themselves-from-module-initializers.md) | Snip.Csvkit.Sql's functions register themselves from module initializers | Accepted | 2026-12-18 |
| [0161](ADR-0161-fzf-interactive-finder-is-built-in-parts-over-a-terminal-seam-and-measured-on-a-pseudo-terminal.md) | fzf's interactive finder is built in parts over a terminal seam and measured on a pseudo-terminal | Accepted | 2026-12-18 |
| [0162](ADR-0162-babel-number-symbols-for-csvkit-locales-come-from-cldr-49.md) | Babel's number symbols for csvkit's -L locales come from CLDR 49 | Accepted | 2026-12-18 |
| [0163](ADR-0163-csvstat-formats-numbers-in-en-us-and-agate-aggregations-live-in-snip-csvkit-agate.md) | csvstat formats numbers in en_US, and agate's aggregations live in Snip.Csvkit.Agate | Accepted | 2026-12-18 |
| [0164](ADR-0164-miller-dsl-redirects-write-through-file-pipe-and-record-writer-seams.md) | Miller's DSL redirects write through file, pipe and record-writer seams | Accepted | 2026-12-18 |
| [0165](ADR-0165-fzf-action-groups-are-named-by-assembly-attributes-and-dispatched-from-one-keymap.md) | fzf's action groups are named by assembly attributes and dispatched from one keymap | Accepted | 2026-12-18 |
| [0166](ADR-0166-fzf-borders-are-painted-into-the-frame-and-a-label-fzf-starts-left-of-the-screen-lands-where-the-terminal-leaves-it.md) | fzf's borders are painted into the frame, and a label fzf starts left of the screen lands where the terminal leaves it | Accepted | 2026-12-18 |
| [0167](ADR-0167-csvkit-sql-printf-and-quote-read-a-real-s-digits-exactly.md) | Snip.Csvkit.Sql's printf() and quote() read a REAL's digits exactly | Accepted | 2026-12-18 |
| [0168](ADR-0168-snip-data-answers-not-yet-ported-for-millers-unported-verbs-formats-and-flags.md) | snip data answers "not yet ported" for Miller's unported verbs, formats and flags | Accepted | 2026-12-18 |
| [0169](ADR-0169-fzf-s-real-terminal-waits-for-input-with-select-and-reads-windows-keys-as-console-records.md) | fzf's real terminal waits for input with select and reads Windows keys as console records | Accepted | 2026-12-21 |
| [0170](ADR-0170-csvkit-sql-date-functions-follow-the-observed-shell-and-are-null-where-local-time-is-undefined.md) | Snip.Csvkit.Sql's date functions follow the observed shell, and are NULL where local time is undefined | Accepted | 2026-12-21 |
| [0171](ADR-0171-csvkit-sql-s-session-keeps-transactions-and-single-statements-as-cpython-s-sqlite3-does.md) | Snip.Csvkit.Sql's session keeps transactions and single statements as CPython's sqlite3 does | Accepted | 2026-12-21 |
| [0172](ADR-0172-snip-csvkit-sqlite-reads-a-database-file-whole-or-refuses-it.md) | Snip.Csvkit.Sqlite reads a database file whole or refuses it | Accepted | 2026-12-21 |
| [0173](ADR-0173-csvkit-sql-s-catalogue-lists-its-objects-as-sqlite-schema-with-no-pages.md) | Snip.Csvkit.Sql's catalogue lists its objects as sqlite_schema does, with no pages | Accepted | 2026-12-21 |
| [0174](ADR-0174-snip-csvkit-sqlite-saves-a-database-by-replacing-its-file-whole.md) | Snip.Csvkit.Sqlite saves a database by replacing its file whole | Accepted | 2026-12-21 |
| [0175](ADR-0175-snip-csv-expands-arguments-on-windows-once-before-the-tool-runs.md) | snip csv expands arguments on Windows once, before the tool runs | Accepted | 2026-12-21 |
| [0176](ADR-0176-snip-search-applies-ripgrep-s-file-rules-itself-prints-each-file-whole-and-refuses-what-is-not-ported.md) | snip search applies ripgrep's file rules itself, prints each file whole, and refuses what is not ported | Accepted | 2026-12-21 |
| [0177](ADR-0177-a-command-of-fzf-s-finder-gets-the-terminal-by-name-and-become-runs-it-as-a-child.md) | A command of fzf's finder gets the terminal by name, and become runs it as a child | Accepted | 2026-12-22 |
| [0178](ADR-0178-csvkit-sql-counts-expression-depth-as-sqlite-and-parses-and-runs-on-a-deep-stack.md) | Snip.Csvkit.Sql counts expression depth as SQLite does, and parses and runs on a deep stack | Accepted | 2026-12-22 |
| [0179](ADR-0179-csvkit-s-database-connection-saves-a-file-only-when-its-contents-changed.md) | csvkit's database connection saves a file only when its contents changed | Accepted | 2026-12-22 |
| [0180](ADR-0180-fzf-s-finder-writes-its-standard-streams-without-system-console-off-windows.md) | fzf's finder writes its standard streams without System.Console off Windows | Accepted | 2026-12-22 |
| [0181](ADR-0181-csvsql-and-sql2csv-close-their-database-connection-after-a-failure-and-report-both-errors.md) | csvsql and sql2csv close their database connection after a failure and report both errors | Accepted | 2026-12-22 |
| [0182](ADR-0182-csvkit-sql-checks-a-view-s-expansion-before-it-runs-and-keeps-its-rows-for-the-statement.md) | Snip.Csvkit.Sql checks a view's expansion before it runs it, and keeps its rows for the statement | Accepted | 2026-12-22 |
| [0185](ADR-0185-snip-opens-its-standard-streams-itself-off-windows-in-the-shared-snip-standardstreams.md) | snip opens its standard streams itself off Windows, in the shared Snip.StandardStreams | Accepted | 2026-12-22 |
| [0183](ADR-0183-the-mcp-server-reads-database-files-but-never-creates-or-changes-one.md) | The MCP server reads database files but never creates or changes one | Accepted | 2026-12-22 |
| [0184](ADR-0184-csvkit-tools-name-a-file-that-cannot-be-opened-as-cpythons-open-does.md) | csvkit tools name a file that cannot be opened as CPython's open does | Accepted | 2026-12-22 |
| [0188](ADR-0188-snip-disk-keeps-gdu-s-web-ui-profiling-and-self-update-refused.md) | snip disk keeps gdu's web UI, profiling and self-update refused | Accepted | 2026-12-22 |
| [0189](ADR-0189-miller-box-and-fixed-width-input-reuse-the-pprint-table-code.md) | Miller's box format and fixed-width PPRINT input reuse the PPRINT table code, and columns are shared between inputs | Accepted | 2026-12-22 |
| [0192](ADR-0192-snip-ends-a-command-when-the-reader-of-its-output-has-gone.md) | snip ends a command when the reader of its output has gone | Accepted | 2026-12-22 |
| [0191](ADR-0191-snip-standardstreams-has-a-standard-output-stream-that-reports-a-gone-reader.md) | Snip.StandardStreams has a standard output stream that reports a gone reader | Accepted | 2026-12-22 |
| [0190](ADR-0190-snip-view-colours-through-a-line-of-segments-and-leaves-unlicensed-syntaxes-plain.md) | snip view colours through a line of segments and leaves unlicensed syntaxes plain | Accepted | 2026-12-22 |
| [0195](ADR-0195-the-csvkit-and-duff-differential-tests-run-in-a-linux-container.md) | The csvkit and duff differential tests run in a Linux container | Accepted | 2026-12-22 |
| [0196](ADR-0196-gdu-s-terminal-ui-is-drawn-by-hand-over-a-shared-terminal-device.md) | gdu's terminal UI is drawn by hand over a shared terminal device | Accepted | 2026-12-22 |
| [0197](ADR-0197-gdu-s-tree-changes-in-place-and-finds-hard-links-by-walking-it.md) | gdu's tree changes in place and finds hard links by walking it | Accepted | 2026-12-22 |
| [0199](ADR-0199-a-jq-error-is-offered-to-the-generators-whose-outputs-were-consumed.md) | A jq error is offered to the generators whose outputs were consumed | Accepted | 2026-12-22 |
| [0198](ADR-0198-snip-view-starts-bat-s-pager-behind-a-seam-and-refuses-the-builtin-one-at-a-terminal.md) | snip view starts bat's pager behind a seam, and refuses the builtin one at a terminal | Accepted | 2026-12-22 |
| [0200](ADR-0200-gdu-s-key-actions-act-through-the-session-s-seams.md) | gdu's key actions act through the session's seams | Accepted | 2026-12-22 |
| [0201](ADR-0201-snip-list-counts-lines-of-code-by-eza-s-measured-rules-each-build-s-own.md) | snip list counts lines of code by eza's measured rules, each build's own | Accepted | 2026-12-22 |
| [0202](ADR-0202-snip-disk-completes-from-gdu-s-measured-help-and-by-gdu-s-name.md) | snip disk completes from gdu's measured help, and by gdu's name | Accepted | 2026-12-22 |
| [0203](ADR-0203-snip-list-s-git-columns-follow-the-arguments-repositories-as-eza-s-do.md) | snip list's git columns follow the FILE arguments' repositories, as eza's do | Accepted | 2026-12-22 |
| [0204](ADR-0204-snip-disk-deletes-below-a-scanned-root-and-never-through-a-link.md) | snip disk deletes only below a scanned root, and never through a link | Accepted | 2026-12-22 |
| [0205](ADR-0205-snip-disk-stores-scans-in-gdu-s-sqlite-database-and-matches-what-it-holds-not-its-bytes.md) | snip disk stores scans in gdu's SQLite database, and matches what it holds, not its bytes | Accepted | 2026-12-22 |
| [0206](ADR-0206-fzf-text-is-split-into-words-by-one-parser-in-snip-fzf-options.md) | fzf text is split into words by one parser, in Snip.Fzf.Options | Accepted | 2026-12-22 |
| [0208](ADR-0208-a-command-s-ai-help-may-open-with-its-own-heading-which-replaces-snip-s.md) | A command's AI help may open with its own heading, which replaces snip's | Accepted | 2026-12-22 |
| [0219](ADR-0219-snip-disk-lists-a-windows-junction-as-a-file-of-no-bytes-told-by-its-reparse-tag.md) | snip disk lists a Windows junction as a file of no bytes, told by its reparse tag | Accepted | 2026-12-22 |
| [0213](ADR-0213-the-mcp-server-only-reads-no-call-writes-a-file-or-starts-a-program.md) | The MCP server only reads: no call writes a file or starts a program | Accepted | 2026-12-22 |
| [0216](ADR-0216-snip-list-reads-link-targets-attributes-and-mounts-through-their-own-seams.md) | snip list reads link targets, extended attributes and mounts through their own seams | Accepted | 2026-12-22 |
| [0211](ADR-0211-jq-date-builtins-answer-as-each-platform-s-own-jq-build.md) | jq's date builtins answer as each platform's own jq build | Accepted | 2026-12-22 |
| [0217](ADR-0217-snip-view-asks-the-terminal-for-its-colours-and-does-not-lose-what-is-typed.md) | snip view asks the terminal for its colours as bat does, and does not lose what is typed meanwhile | Accepted | 2026-12-22 |
| [0214](ADR-0214-snip-disk-follows-a-link-given-as-a-root-and-reports-broken-links-as-gdu-does.md) | snip disk follows a link given as a root, and reports broken links as gdu does | Accepted | 2026-12-22 |
| [0224](ADR-0224-csvkit-tools-share-one-translation-of-cpython-s-json-and-repr-float-in-snip-csvkit-agate.md) | csvkit tools share one translation of CPython's json and repr(float), in Snip.Csvkit.Agate | Accepted | 2026-12-22 |
| [0215](ADR-0215-snip-disk-browses-archives-with-its-own-zip-and-tar-readers-and-bounds-what-they-read.md) | snip disk browses archives with its own zip and tar readers, and bounds what they read | Superseded by ADR-0343 (bzip2 and xz) | 2026-12-22 |
| [0223](ADR-0223-in2csv-reads-xls-by-hand-as-xlrd-does-with-bounds-on-damaged-files.md) | in2csv reads xls by hand as xlrd does, with bounds on damaged files | Accepted | 2026-12-22 |
| [0225](ADR-0225-snip-list-goes-on-past-a-directory-or-entry-it-cannot-read-as-eza-does.md) | snip list goes on past a directory or entry it cannot read, as eza does | Accepted | 2026-12-22 |
| [0230](ADR-0230-snip-json-reads-tz-on-windows-as-the-universal-c-runtime-does.md) | snip json reads TZ on Windows as the Universal C Runtime does | Accepted | 2026-12-22 |
| [0233](ADR-0233-miller-s-remaining-verbs-go-into-family-libraries-over-one-contract-and-each-format-registers-itself.md) | Miller's remaining verbs go into family libraries over one contract, and each format registers itself | Accepted | 2026-12-22 |
| [0231](ADR-0231-snip-fuzzy-restores-bracketed-paste-mode-as-reported-and-never-types-a-broken-report.md) | snip fuzzy leaves bracketed paste mode as the terminal reported it, and never types a broken report into the query | Accepted | 2026-12-22 |
| [0234](ADR-0234-bzip2-and-xz-are-decoded-as-streams-in-the-shared-snip-decompression.md) | bzip2 and xz are decoded as streams in the shared Snip.Decompression | Accepted | 2026-12-22 |
| [0235](ADR-0235-snip-disk-lists-mounted-disks-as-gdu-does-and-stays-interruptible-while-a-mount-is-silent.md) | snip disk lists mounted disks as gdu does, and stays interruptible while a mount is silent | Accepted | 2026-12-22 |
| [0242](ADR-0242-a-miller-separator-byte-outside-valid-utf-8-is-held-as-a-lone-surrogate.md) | A Miller separator byte outside valid UTF-8 is held as a lone surrogate | Accepted | 2026-12-22 |
| [0243](ADR-0243-miller-random-numbers-port-gos-math-rand-generator.md) | Miller's random numbers come from a port of Go's math/rand generator | Accepted | 2026-12-22 |
| [0237](ADR-0237-snip-list-shows-link-targets-the-running-user-and-grid-rows-as-measured.md) | snip list shows link targets, the running user's cells and EZA_GRID_ROWS as measured | Accepted | 2026-12-22 |
| [0239](ADR-0239-snip-view-describes-its-own-program-and-bundled-notices-and-clears-only-bat-s-three-cache-files.md) | snip view's --diagnostic describes Snip, its --acknowledgements list what Snip bundles, and cache --clear deletes only bat's three files | Accepted | 2026-12-22 |
| [0240](ADR-0240-a-miller-verb-can-emit-a-record-with-a-context-of-its-own.md) | A Miller verb can emit a record with a context of its own | Accepted | 2026-12-22 |
| [0249](ADR-0249-a-cut-gdu-export-shapes-what-the-writer-asks-for-and-uses-no-stack-for-depth.md) | A cut gdu export shapes what the writer asks for, and uses no stack for depth | Accepted | 2026-12-23 |
| [0254](ADR-0254-a-miller-dsl-program-goes-on-on-a-fresh-stack-when-the-current-one-is-nearly-full.md) | A Miller DSL program goes on on a fresh stack when the current one is nearly full | Accepted | 2026-12-23 |
| [0256](ADR-0256-miller-s-record-verbs-check-regexes-as-go-does-and-held-output-is-bounded.md) | Miller's grep checks its regex with the separators' Go syntax reader and never backtracks, and held output is bounded | Accepted | 2026-12-23 |
| [0259](ADR-0259-miller-string-functions-match-regexes-without-backtracking.md) | Miller's string functions match regexes without backtracking | Accepted | 2026-12-23 |
| [0253](ADR-0253-miller-yaml-input-decodes-in-two-steps-on-the-heap-with-limits-of-its-own.md) | Miller's YAML input decodes in two steps on the heap, with limits of its own beside mlr's | Accepted | 2026-12-23 |
| [0261](ADR-0261-snip-disk-walks-a-tree-of-any-depth-without-the-stack-and-joins-an-imported-items-path-when-asked.md) | snip disk walks a tree of any depth without the stack, and joins an imported item's path when asked | Accepted | 2026-12-23 |
| [0262](ADR-0262-miller-verbs-sort-through-the-dsls-sort-and-exit-2-where-mlr-panics-on-a-record.md) | Miller's counting verbs sort through the DSL's sort, and exit 2 where mlr panics on a record | Accepted | 2026-12-23 |
| [0258](ADR-0258-miller-s-field-verbs-carry-go-s-case-tables-and-share-reshape-s-sort-sources.md) | Miller's field verbs carry Go's case tables and share reshape's sort sources | Accepted | 2026-12-23 |
| [0264](ADR-0264-snip-disk-measures-exclusive-size-after-the-walk-and-opens-no-link-pipe-or-device.md) | snip disk measures exclusive size after the walk, and opens no link, pipe or device | Accepted | 2026-12-23 |
| [0255](ADR-0255-miller-s-tee-and-split-give-their-files-every-record-and-fail-when-a-file-does-not-take-one.md) | Miller's tee and split give their files every record, and fail when a file does not take one | Accepted | 2026-12-23 |
| [0270](ADR-0270-the-five-licence-questions-are-settled-by-own-code-own-text-and-one-theme-fewer.md) | The five licence questions of BL-614 are answered: three rewrites, one removal, one notice kept | Accepted | 2026-12-23 |
| [0263](ADR-0263-go-regular-expressions-run-on-a-shared-go-machine-behind-dotnets-regex.md) | Go regular expressions run on a shared Go machine behind .NET's Regex | Accepted | 2026-12-23 |
| [0266](ADR-0266-snip-disk-reads-its-config-file-without-the-stack-and-to-yaml-v3-s-depth.md) | snip disk reads its config file without the stack, and to yaml.v3's depth | Accepted | 2026-12-23 |
| [0273](ADR-0273-the-rolling-preview-is-published-without-a-macos-build-that-got-no-runner.md) | The rolling preview is published without a macOS build that got no runner | Accepted | 2026-12-23 |
| [0265](ADR-0265-miller-verbs-share-one-value-text-and-group-by-a-form-that-stays-in-line-with-the-value.md) | Miller's verbs share one value text, and group by a form of it that stays in line with the value's size | Accepted | 2026-12-23 |
| [0271](ADR-0271-snip-view-leaves-out-bats-darkneon-theme.md) | snip view leaves out bat's DarkNeon theme | Accepted | 2026-12-23 |
| [0275](ADR-0275-snip-list-prints-its-own-help-text-version-line-and-two-messages.md) | snip list prints its own help text, version line and two messages | Accepted | 2026-12-23 |
| [0267](ADR-0267-snip-data-finds-time-zones-by-name-where-mlr-does-and-stops-on-a-tz-that-names-none.md) | snip data finds time zones by name where mlr does, and stops on a TZ that names none | Accepted | 2026-12-23 |
| [0276](ADR-0276-stats2-finds-eigenvalues-with-snip-s-own-closed-form.md) | stats2's principal components use Snip's own closed-form eigensolver | Accepted | 2026-12-23 |
| [0277](ADR-0277-a-long-then-chain-in-snip-data-goes-on-on-a-fresh-stack.md) | A long then chain in snip data goes on on a fresh stack | Accepted | 2026-12-23 |
| [0269](ADR-0269-snip-data-prints-millers-lists-whole-and-stops-its-descriptions-at-the-first-unported-part.md) | snip data prints Miller's lists whole, and stops its descriptions at the first unported part | Accepted | 2026-12-23 |
| [0268](ADR-0268-miller-dsl-functions-walk-nested-values-on-the-heap-and-share-the-verbs-value-text.md) | Miller's DSL functions walk nested values on the heap and share the verbs' value text | Accepted | 2026-12-23 |
| [0272](ADR-0272-jq-programs-are-parsed-by-snips-own-loop-over-tables-derived-from-jqs-grammar.md) | jq programs are parsed by Snip's own loop, over tables derived from jq's grammar | Accepted | 2026-12-23 |
| [0279](ADR-0279-snip-disk-writes-gdus-config-file-and-log-and-says-set-where-gdu-prints-an-address.md) | snip disk writes gdu's config file and log, and says (set) where gdu prints a memory address | Accepted | 2026-12-23 |
| [0282](ADR-0282-a-snip-data-run-changes-its-own-copy-of-the-environment.md) | A snip data run changes its own copy of the environment | Accepted | 2026-12-23 |
| [0287](ADR-0287-miller-s-bars-and-histograms-have-a-longest-size-and-take-memory-only-for-their-data.md) | Miller's bars and histograms have a longest size, and take memory only for their data | Accepted | 2026-12-23 |
| [0288](ADR-0288-bootstrap-ci-sorts-as-go-does-and-stops-at-once-when-its-resamples-cannot-fit-in-memory.md) | bootstrap-ci sorts as Go does, and stops at once when its resamples cannot fit in memory | Accepted | 2026-12-23 |
| [0291](ADR-0291-snip-is-worked-on-from-any-clone-and-a-computer-can-be-retired.md) | Snip is worked on from any clone, and a computer can be retired | Accepted | 2026-12-23 |
| [0296](ADR-0296-snip-csvkit-sqlite-looks-for-an-unfinished-transaction-beside-both-names-and-again-after-reading.md) | Snip.Csvkit.Sqlite looks for an unfinished transaction beside both names of a database, and again after reading | Accepted | 2026-12-23 |
| [0294](ADR-0294-snip-disk-colours-its-listing-at-a-terminal-as-gdu-does-and-writes-names-unchanged.md) | snip disk colours its listing at a terminal as gdu does, and writes names unchanged | Accepted | 2026-12-23 |
| [0299](ADR-0299-snip-csvkit-sqlite-keeps-triggers-it-did-not-have-to-run-and-statistics-when-it-saves.md) | Snip.Csvkit.Sqlite keeps triggers it did not have to run, and ANALYZE's statistics, when it saves | Accepted | 2026-12-23 |
| [0302](ADR-0302-snip-fuzzy-starts-a-command-in-its-own-process-group-with-posix-spawn-and-kills-it-only-while-its-shell-is-unreaped.md) | snip fuzzy starts a command in its own process group with posix_spawn, and kills the group only while its shell is unreaped | Accepted | 2026-12-23 |
| [0298](ADR-0298-snip-data-takes-the-pipe-of-an-msys-terminal-for-a-terminal-by-its-name.md) | snip data takes the pipe of an MSYS terminal for a terminal, by its name | Accepted | 2026-12-23 |
| [0304](ADR-0304-on-windows-a-csvkit-tool-reports-a-directory-as-the-c-runtime-does.md) | On Windows a csvkit tool reports a directory as the C runtime does | Accepted | 2026-12-23 |
| [0297](ADR-0297-snip-disk-reads-names-by-their-bytes-on-linux-and-macos.md) | snip disk reads names by their bytes on Linux and macOS | Accepted | 2026-12-23 |
| [0303](ADR-0303-csvkit-sql-compiles-a-view-by-running-its-select-over-one-row-of-nulls.md) | Snip.Csvkit.Sql compiles a view by running its SELECT over one row of NULLs | Accepted | 2026-12-23 |
| [0300](ADR-0300-snip-csv-reports-a-file-name-net-refuses-as-python-does-and-never-runs-a-query-files-name-as-sql.md) | snip csv reports a file name .NET refuses as Python does, and never runs a query file's name as SQL | Accepted | 2026-12-23 |
| [0306](ADR-0306-miller-exp-log-log10-and-erfc-use-the-dsl-librarys-own-ports-of-gos-amd64-exp-and-log.md) | Miller's exp, log, log10 and erfc use the DSL library's own ports of Go's amd64 Exp and Log | Accepted | 2026-12-23 |
| [0305](ADR-0305-in2csv-creates-a-sheets-file-where-open-does-also-for-a-name-that-leaves-the-folder.md) | in2csv creates a sheet's file where Python's open does, also for a name that leaves the folder | Accepted | 2026-12-23 |
| [0308](ADR-0308-csvkit-tools-open-an-input-file-with-the-sharing-cpython-s-open-has.md) | csvkit tools open an input file with the sharing CPython's open has | Accepted | 2026-12-23 |
| [0301](ADR-0301-snip-search-holds-a-file-as-one-text-to-match-across-lines-and-bounds-the-time-a-search-takes.md) | snip search holds a file as one text to match across lines, and bounds the time a search takes | Accepted | 2026-12-23 |
| [0311](ADR-0311-snip-csvkit-sql-holds-a-files-triggers-and-refuses-a-write-to-their-table-as-the-statement-runs.md) | Snip.Csvkit.Sql holds a file's triggers, and refuses a write to their table as the statement runs | Accepted | 2026-12-23 |
| [0314](ADR-0314-bat-highlighting-follows-syntect-5-3-and-writes-out-onigurumas-calls.md) | bat's highlighting follows syntect 5.3.0, and Oniguruma's subexpression calls are written out | Accepted | 2026-12-23 |
| [0315](ADR-0315-snip-disk-s-r-key-scans-without-checking-first-and-a-stopped-rescan-replaces-the-listing.md) | snip disk's r key scans without checking first, and a stopped rescan replaces the listing | Accepted | 2026-12-23 |
| [0316](ADR-0316-snip-disk-deletes-marked-items-one-by-one-in-listed-order-and-stops-at-the-first-that-fails.md) | snip disk deletes marked items one by one in listed order, and stops at the first that fails | Accepted | 2026-12-23 |
| [0310](ADR-0310-terminal-uis-are-compared-on-windows-in-pseudo-consoles-running-side-by-side.md) | Terminal UIs are compared on Windows in pseudo-consoles running side by side | Accepted | 2026-12-23 |
| [0312](ADR-0312-snip-disk-starts-a-shell-and-opens-items-as-gdu-does-but-never-by-a-path-that-depends-on-the-listed-directory.md) | snip disk starts a shell and opens items as gdu does, but never by a path that depends on the listed directory | Accepted | 2026-12-23 |
| [0307](ADR-0307-snip-data-decodes-gzip-and-zlib-input-with-its-own-port-of-gos-inflate.md) | snip data decodes gzip and zlib input with its own port of Go's inflate | Accepted | 2026-12-23 |
| [0317](ADR-0317-snip-search-prints-each-match-as-it-is-found-on-one-thread-and-holds-output-back-as-ripgrep-does.md) | snip search prints each match as it is found on one thread, and holds output back as ripgrep does | Accepted | 2026-12-23 |
| [0319](ADR-0319-snip-view-pages-colours-and-decorates-by-itself-at-a-terminal.md) | snip view pages, colours and decorates by itself at a terminal | Accepted | 2026-12-23 |
| [0318](ADR-0318-snip-disk-s-filters-follow-gdu-s-and-take-the-marks-away-at-once.md) | snip disk's filters follow gdu's, and take the marks away at once | Accepted | 2026-12-23 |
| [0313](ADR-0313-snip-disk-s-file-viewer-reads-beside-the-ui-holds-64-mib-and-shows-errors-that-can-be-closed.md) | snip disk's file viewer reads beside the UI, holds 64 MiB, and shows errors that can be closed | Accepted | 2026-12-23 |
| [0320](ADR-0320-snip-disk-puts-the-config-file-s-colours-into-tags-as-gdu-does-and-draws-what-is-no-tag-as-text.md) | snip disk puts the config file's colours into tags as gdu does, and draws what is no tag as text | Accepted | 2026-12-23 |
| [0323](ADR-0323-snip-data-passes-comments-down-the-record-stream.md) | snip data passes comments down the record stream, and drops those of join's left file | Accepted | 2026-12-23 |
| [0322](ADR-0322-snip-search-debug-and-trace-print-ripgreps-messages-but-those-about-its-own-engine.md) | snip search --debug and --trace print ripgrep's messages, but those about its own engine | Accepted | 2026-12-23 |
| [0324](ADR-0324-snip-find-colours-links-modes-and-special-files-as-the-lscolors-crate-does.md) | snip find colours links, modes and special files as the lscolors crate does | Accepted | 2026-12-23 |
| [0321](ADR-0321-snip-data-gives-a-prepipe-command-the-file-itself-and-stops-what-outlives-its-reading.md) | snip data gives a prepipe command the file itself, and stops what outlives its reading | Accepted | 2026-12-23 |
| [0326](ADR-0326-snip-list-reads-a-strangers-git-folder-as-eza-does-within-bounds.md) | snip list reads a stranger's .git folder as eza does, within bounds | Accepted | 2026-12-23 |
| [0325](ADR-0325-snip-fuzzy-ties-results-to-the-search-that-asked-for-them-where-fzf-takes-any.md) | snip fuzzy ties results to the search that asked for them, where fzf takes any | Accepted | 2026-12-23 |
| [0327](ADR-0327-a-test-follows-the-compiled-ports-to-find-a-side-effect-that-does-not-ask-the-gate.md) | A test follows the compiled ports to find a side effect that does not ask the gate | Accepted | 2026-12-23 |
| [0328](ADR-0328-snip-disk-keeps-its-database-in-step-with-the-terminal-ui-and-deletes-only-what-is-still-as-stored.md) | snip disk keeps its database in step with the terminal UI, and deletes only what is still as stored | Accepted | 2026-12-23 |
| [0333](ADR-0333-snip-list-paints-a-windows-links-kind-as-a-pipe-and-the-archive-letter-as-a-file.md) | snip list paints a Windows link's kind as a pipe and the archive letter as a file | Accepted | 2026-12-23 |
| [0334](ADR-0334-snip-list-escapes-the-control-characters-of-a-name-that-eza-escapes-and-no-others.md) | snip list escapes the control characters of a name that eza escapes, and no others | Accepted | 2026-12-23 |
| [0329](ADR-0329-snip-data-i-replaces-a-file-only-with-the-complete-output-of-a-run-that-succeeded.md) | snip data -I replaces a file only with the complete output of a run that succeeded | Accepted | 2026-12-23 |
| [0332](ADR-0332-snip-list-lets-l-g-win-over-t-and-prints-drives-and-asked-for-grids-as-eza-does.md) | snip list lets -l -G win over -T, and prints drives and asked-for grids as eza does | Accepted | 2026-12-23 |
| [0336](ADR-0336-snip-fuzzy-carries-ansi-colour-between-lines-as-parsed-state-read-by-one-parser.md) | snip fuzzy carries --ansi colour between lines as parsed state, read by one parser | Accepted | 2026-12-23 |
| [0345](ADR-0345-snip-data-reads-10000-records-on-after-head-is-done-then-stops.md) | snip data reads 10,000 records on after head is done, then stops | Accepted | 2026-12-23 |
| [0338](ADR-0338-snip-find-lays-out-fds-help-as-clap-does-and-prints-fds-version.md) | snip find lays out fd's help as clap does, and prints fd's version | Accepted | 2026-12-23 |
| [0343](ADR-0343-snip-disk-browses-bzip2-and-xz-tar-files-after-gdus-check-of-an-xz-files-dictionaries.md) | snip disk browses bzip2 and xz tar files, after gdu's check of an xz file's dictionaries | Accepted | 2026-12-23 |
| [0341](ADR-0341-a-float-format-belongs-to-its-snip-data-run-and-has-a-longest-size.md) | A float format belongs to its snip data run, and has a longest size | Accepted | 2026-12-23 |
| [0349](ADR-0349-snip-data-s-colours-belong-to-the-run-and-a-callers-writer-gets-them-only-when-it-asks.md) | snip data's colours belong to the run, and a caller's writer gets them only when it asks | Accepted | 2026-12-23 |
| [0344](ADR-0344-snip-list-keeps-the-directorys-own-order-off-windows-for-entries-that-sort-alike.md) | snip list keeps the directory's own order off Windows for entries that sort alike | Accepted | 2026-12-23 |
| [0347](ADR-0347-publish-integration-results-from-a-job-that-runs-no-downloaded-program.md) | Publish the Integration results from a job that runs no downloaded program | Accepted | 2026-12-23 |
| [0340](ADR-0340-snip-search-follows-ripgrep-s-buffer-and-position-to-count-the-bytes-searched.md) | snip search follows ripgrep's buffer and position to count the bytes searched | Accepted | 2026-12-23 |
| [0348](ADR-0348-an-mcp-tool-call-returns-at-most-500-000-characters-and-16-run-at-once.md) | An MCP tool call returns at most 500,000 characters, and 16 run at once | Accepted | 2026-12-23 |
| [0356](ADR-0356-snip-disk-shows-gdu-s-disk-screen-and-keeps-every-action-on-the-disk-shown.md) | snip disk shows gdu's disk screen and keeps every action on the disk shown | Accepted | 2026-12-24 |
| [0346](ADR-0346-no-key-of-snip-disk-s-terminal-ui-acts-on-what-lies-in-a-browsed-archive.md) | No key of snip disk's terminal UI acts on what lies in a browsed archive | Accepted | 2026-12-23 |
| [0351](ADR-0351-snip-csvkit-sql-undoes-a-statement-on-a-strict-type-error-and-refuses-a-file-whose-rows-break-its-types.md) | Snip.Csvkit.Sql undoes a statement on a STRICT type error, and refuses a file whose rows break its types | Accepted | 2026-12-23 |
| [0352](ADR-0352-snip-search-refuses-patterns-by-their-structure-and-an-estimate-of-ripgrep-s-size.md) | snip search refuses patterns by their structure and an estimate of ripgrep's size | Accepted | 2026-12-23 |
| [0355](ADR-0355-snip-view-keeps-custom-syntaxes-and-themes-in-one-checked-file-of-its-own.md) | snip view keeps custom syntaxes and themes in one checked file of its own | Accepted | 2026-12-24 |
| [0357](ADR-0357-a-virtual-generated-column-is-computed-when-read-and-a-stored-one-is-read-as-the-file-has-it.md) | A VIRTUAL generated column is computed when read, and a STORED one is read as the file has it | Accepted | 2026-12-24 |
| [0362](ADR-0362-a-preview-build-that-has-started-finishes-and-the-preview-never-moves-back.md) | A preview build that has started finishes, and the preview never moves back | Accepted | 2026-12-24 |
| [0359](ADR-0359-snip-data-keeps-the-pipe-of-a-command-open-until-a-write-waits.md) | snip data keeps the pipe of a command open until a write waits | Accepted | 2026-12-24 |
| [0363](ADR-0363-snip-disk-writes-a-listing-while-it-makes-it-16-thousand-characters-at-a-time.md) | snip disk writes a listing while it makes it, 16 thousand characters at a time | Accepted | 2026-12-24 |
| [0365](ADR-0365-snip-disk-reads-ignore-files-and-extreme-sizes-as-go-does-on-x64.md) | snip disk reads ignore files and extreme sizes as Go does on x64 | Accepted | 2026-12-24 |
| [0364](ADR-0364-a-without-rowid-table-s-rows-are-numbered-in-memory-and-known-by-their-key-in-the-file.md) | A WITHOUT ROWID table's rows are numbered in memory and known by their key in the file | Accepted | 2026-12-24 |
| [0353](ADR-0353-each-mcp-tool-call-runs-in-a-process-of-its-own-with-a-memory-limit.md) | Each MCP tool call runs in a process of its own, with a memory limit | Accepted | 2026-12-24 |
| [0368](ADR-0368-snip-data-reads-whole-files-as-bytes-in-utf-8-and-template-refuses-a-name-it-would-change.md) | snip data reads whole files as UTF-8 with any mark kept, and template refuses a name it would change | Accepted | 2026-12-24 |
| [0366](ADR-0366-snip-disk-looks-at-the-database-s-path-with-lstat-at-the-start-and-before-each-replacement.md) | snip disk looks at the database's path with lstat at the start and before each replacement | Accepted | 2026-12-24 |
| [0373](ADR-0373-a-pattern-nested-too-deep-is-refused-after-its-syntax-and-before-it-is-compiled.md) | A pattern nested too deep is refused after its syntax and before it is compiled | Accepted | 2026-12-24 |
| [0374](ADR-0374-snip-data-x-stops-at-the-writer-and-an-error-carries-its-reason-only-then.md) | snip data -x stops at the writer, and an error carries its reason only then | Accepted | 2026-12-24 |
| [0382](ADR-0382-snip-duplicates-drops-one-cr-before-lf-from-names-on-windows.md) | snip duplicates drops one CR before LF from the names on standard input on Windows | Accepted | 2026-12-24 |
| [0383](ADR-0383-an-ignore-file-that-was-found-is-read-only-when-it-is-a-regular-file.md) | An ignore file that was found is read only when it is a regular file | Accepted | 2026-12-24 |
| [0385](ADR-0385-snip-search-simulates-a-pattern-that-repeats-what-can-match-no-text.md) | snip search simulates a pattern that repeats what can match no text | Accepted | 2026-12-24 |
| [0381](ADR-0381-a-cancelled-run-ends-with-operationcanceledexception-and-leaves-calls-that-wait-behind.md) | A cancelled run ends with OperationCanceledException and leaves calls that wait behind | Accepted | 2026-12-24 |
| [0386](ADR-0386-snip-ai-help-promises-only-what-a-command-takes-and-a-test-runs-every-promise.md) | snip --ai-help promises only what a command takes, and a test runs every promise | Accepted | 2026-12-24 |
| [0380](ADR-0380-a-program-named-without-a-directory-is-found-as-its-upstream-finds-it-never-in-the-current-directory-first.md) | A program named without a directory is found as its upstream finds it, never in the current directory first | Accepted | 2026-12-24 |
| [0389](ADR-0389-snip-disk-keeps-an-8-3-short-name-in-a-path-on-windows-as-gdu-does.md) | snip disk keeps an 8.3 short name in a path on Windows, as gdu does | Accepted | 2026-12-24 |
| [0388](ADR-0388-snip-list-reports-a-name-no-file-can-have-and-refuses-names-that-are-not-utf-8.md) | snip list reports a name no file can have as eza does, and refuses names that are not UTF-8 | Accepted | 2026-12-24 |
| [0395](ADR-0395-a-difference-becomes-a-task-only-when-it-matters-to-somebody-who-uses-snip.md) | A difference becomes a task only when it matters to somebody who uses Snip | Accepted | 2026-12-24 |
| [0398](ADR-0398-snip-search-starts-its-programs-as-rg-does-and-gives-cmd-exe-nothing-to-run-in-a-file-name.md) | snip search starts its programs as rg does, and gives cmd.exe nothing to run in a file name | Accepted | 2026-12-24 |
| [0397](ADR-0397-snip-find-opens-each-walked-entry-by-the-name-its-folder-lists-on-windows.md) | snip find opens each walked entry by the name its folder lists on Windows, as fd does | Accepted | 2026-12-24 |
| [0399](ADR-0399-the-snip-executable-expands-wildcards-in-snip-data-s-arguments-on-windows.md) | The snip executable expands wildcards in snip data's arguments on Windows | Accepted | 2026-12-24 |
| [0408](ADR-0408-snip-list-reads-a-windows-link-s-stored-target-itself.md) | snip list reads a Windows link's stored target itself, and follows it as a path | Accepted | 2026-12-24 |
| [0415](ADR-0415-at-a-terminal-snip-shows-control-characters-in-names-and-field-values-as-text-and-leaves-lines-and-programs-output-alone.md) | At a terminal Snip shows control characters in names and field values as text, and leaves lines and programs' output alone | Accepted | 2026-12-24 |
| [0407](ADR-0407-snip-json-computes-the-bessel-functions-itself-on-x86-64-linux.md) | snip json computes the Bessel functions itself on x86-64 Linux, and cbrt stays the machine's | Accepted | 2026-12-24 |
| [0414](ADR-0414-snip-disk-shows-gdu-s-progress-line-at-a-terminal.md) | snip disk shows gdu's progress line at a terminal | Accepted | 2026-12-24 |
| [0412](ADR-0412-jq-generators-await-their-sources-so-recursion-of-any-shape-runs-on-the-heap.md) | jq's generators await their sources, so recursion of any shape runs on the heap | Accepted | 2026-12-24 |
| [0417](ADR-0417-the-snip-and-snip-mcp-executables-stop-ignoring-sigchld-when-they-are-started-with-it-ignored.md) | The snip and snip-mcp executables stop ignoring SIGCHLD when they are started with it ignored | Accepted | 2026-12-24 |
| [0437](ADR-0437-snip-csvkit-sql-finds-rows-by-key-only-where-a-scan-would-give-the-same.md) | Snip.Csvkit.Sql finds rows by key only where a scan would give the same | Accepted | 2026-12-25 |
| [0436](ADR-0436-an-update-of-snip-csvkit-sql-computes-each-row-at-its-turn.md) | An UPDATE of Snip.Csvkit.Sql computes each row at its turn | Accepted | 2026-12-24 |
| [0429](ADR-0429-snip-csvkit-sql-runs-triggers.md) | Snip.Csvkit.Sql runs triggers | Accepted | 2026-12-24 |
| [0425](ADR-0425-snip-fuzzy-f-no-sort-prints-what-each-read-completes.md) | snip fuzzy -f --no-sort prints the matches each read completes, and stops its command when nobody reads them | Accepted | 2026-12-24 |
| [0420](ADR-0420-snip-data-carries-a-byte-that-is-not-utf-8-as-a-lone-surrogate.md) | snip data carries a byte that is not UTF-8 as a lone surrogate, from every input to every output | Accepted | 2026-12-24 |
| [0423](ADR-0423-snip-disk-and-snip-list-read-a-path-argument-by-its-bytes-on-linux-and-macos.md) | snip disk and snip list read a path argument by its bytes on Linux and macOS | Accepted | 2026-12-24 |
| [0426](ADR-0426-snip-view-copies-the-bytes-of-its-input-to-an-output-that-has-bytes.md) | snip view copies the bytes of its input to an output that has bytes, and gives text to one that has none | Accepted | 2026-12-24 |
| [0432](ADR-0432-snip-view-reads-standard-input-as-it-arrives-and-stops-waiting-when-it-is-cancelled.md) | snip view reads standard input as it arrives, as bat does, and stops waiting for it when the run is cancelled | Accepted | 2026-12-24 |
| [0435](ADR-0435-snip-writes-word-classes-with-the-characters-rust-counts.md) | snip search and snip find write word classes with the characters that Rust's regex crate counts, search only for text that has them | Accepted | 2026-12-24 |
| [0441](ADR-0441-snip-search-writes-some-repetitions-before-a-word-boundary-another-way.md) | snip search, snip json and snip find write some repetitions before a word boundary another way for .NET's engine that backtracks | Accepted | 2026-12-25 |
| [0431](ADR-0431-snip-search-puts-one-surrogate-in-the-place-of-a-character-past-u-ffff.md) | snip search puts one surrogate in the place of a character past U+FFFF, in the text and the expression | Accepted | 2026-12-24 |
| [0428](ADR-0428-snip-data-stops-where-a-map-or-array-with-an-absent-value-needs-a-text.md) | snip data stops where a map or array with an absent value needs a text | Accepted | 2026-12-24 |
| [0433](ADR-0433-snip-view-expands-wildcards-on-windows-as-bat-does-but-never-into-an-option.md) | snip view expands wildcards on Windows as bat does, but never into an option | Accepted | 2026-12-24 |
| [0439](ADR-0439-snip-json-looks-at-its-cancellation-at-every-step-and-inside-each-long-operation.md) | snip json looks at its cancellation at every step and inside each long operation | Accepted | 2026-12-25 |
| [0440](ADR-0440-an-mcp-call-reads-no-configuration-file-or-option-variable-of-the-upstreams.md) | An MCP call reads no configuration file or option variable of the upstreams | Accepted | 2026-12-25 |
| [0430](ADR-0430-the-ignore-files-above-a-search-path-are-those-of-its-real-path.md) | The ignore files above a search path are those of its real path | Accepted | 2026-12-25 |
| [0443](ADR-0443-snip-list-walks-into-directories-that-only-files-does-not-name.md) | snip list -R -f walks into directories it does not name, and filters that cancel each other list everything | Accepted | 2026-12-25 |
| [0445](ADR-0445-snip-find-asks-the-system-what-a-file-is-and-who-may-execute-it.md) | snip find asks the system what a file is and whether its user may execute it | Accepted | 2026-12-25 |
| [0446](ADR-0446-snip-data-holds-a-batch-s-output-compactly-and-writes-it-in-pieces.md) | snip data holds a batch's output compactly, writes it in pieces, and stops holding once the verbs have ended | Accepted | 2026-12-25 |
| [0448](ADR-0448-snip-fuzzy-composes-and-decomposes-its-query-with-its-own-unicode-15-tables.md) | snip fuzzy composes and decomposes its query with its own Unicode 15 tables | Accepted | 2026-12-25 |
| [0451](ADR-0451-snip-data-reads-a-prepipe-command-on-after-head-as-a-file-for-ten-seconds-at-most.md) | snip data reads a prepipe command on after head as it reads a file, for ten seconds at most | Accepted | 2026-12-25 |
| [0447](ADR-0447-snip-duplicates-leaves-out-a-file-whose-name-could-be-another-s.md) | snip duplicates leaves out a file whose name could be another file's | Accepted | 2026-12-25 |
| [0449](ADR-0449-snip-json-writes-lazy-repetitions-of-what-can-match-no-text-another-way.md) | snip json writes lazy repetitions of what can match no text another way, and makes a failure of .NET's engine an error | Accepted | 2026-12-25 |
| [0452](ADR-0452-at-a-terminal-snip-search-writes-u-fffd-for-control-characters-in-names-as-ripgrep-does.md) | At a terminal snip search writes U+FFFD for control characters in names, as ripgrep does | Accepted | 2026-12-25 |
| [0450](ADR-0450-the-snip-executable-makes-a-windows-console-act-on-escapes-at-the-first-one-written.md) | The snip executable makes a Windows console act on escapes at the first one written | Accepted | 2026-12-25 |
| [0453](ADR-0453-snip-data-gives-a-command-its-streams-on-windows-without-making-them-inheritable-in-its-own-process.md) | snip data gives a command its streams on Windows without making them inheritable in its own process | Accepted | 2026-12-25 |
| [0460](ADR-0460-gdu-analysis-selects-and-orders-the-listing-as-entries-before-formatting.md) | gdu's analysis selects and orders the listing as entries before formatting | Accepted | 2026-12-26 |
| [0463](ADR-0463-one-concurrency-group-for-each-platform-s-integration-job.md) | One concurrency group for each platform's Integration job | Accepted | 2026-12-26 |
| [0468](ADR-0468-snip-refuses-an-argument-or-working-folder-that-is-not-utf-8-unless-the-command-reads-by-bytes.md) | snip refuses an argument or working folder that is not UTF-8 unless the command reads by bytes | Accepted | 2026-12-26 |
| [0459](ADR-0459-an-mcp-call-that-only-waits-is-ended-after-30-seconds.md) | An MCP call that only waits is ended after 30 seconds | Accepted | 2026-12-26 |
| [0467](ADR-0467-snip-duplicates-compares-and-lists-names-that-are-not-utf-8-by-their-bytes.md) | snip duplicates compares and lists names that are not UTF-8 by their bytes | Accepted | 2026-12-26 |
| [0455](ADR-0455-snip-data-loses-whole-batches-at-an-error-in-its-input.md) | snip data loses whole batches at an error in its input, and reads on, as mlr does | Accepted | 2026-12-26 |
| [0454](ADR-0454-snip-disk-and-snip-find-write-the-bytes-of-a-name-that-is-not-utf-8.md) | snip disk and snip find write the bytes of a name that is not UTF-8 | Accepted | 2026-12-26 |
| [0461](ADR-0461-snip-data-lets-go-of-a-commands-pipe-only-when-the-pipe-has-no-room.md) | snip data lets go of a command's pipe only when the pipe has no room | Accepted | 2026-12-26 |
| [0471](ADR-0471-snip-data-looks-for-a-placeholder-s-number-through-the-whole-handle-table.md) | snip data looks for a placeholder's number through the whole of a command's handle table | Accepted | 2026-12-26 |
| [0458](ADR-0458-go-regular-expressions-find-a-match-before-they-note-groups-and-threads-share-what-they-noted.md) | Go regular expressions find a match before they note groups, and threads share what they noted | Accepted | 2026-12-26 |
| [0456](ADR-0456-snip-search-looks-for-a-long-list-of-plain-texts-with-an-automaton-read-backward.md) | snip search looks for a long list of plain texts with an automaton read backward | Accepted | 2026-12-26 |
| [0469](ADR-0469-snip-find-hands-x-the-bytes-of-a-name-that-is-not-utf-8-through-sh.md) | snip find hands -x and -X the bytes of a name that is not UTF-8 through sh | Accepted | 2026-12-26 |
| [0466](ADR-0466-snip-list-finds-git-s-files-where-eza-does.md) | snip list finds git's configuration where eza does, not where ripgrep does | Accepted | 2026-12-26 |
| [0474](ADR-0474-snip-find-passes-a-commands-output-to-the-processs-own-streams-byte-for-byte.md) | snip find passes a command's output to the process's own streams byte for byte | Accepted | 2026-12-26 |
| [0475](ADR-0475-jq-walks-into-values-run-on-a-heap-stack-and-stop-at-jqs-depth-limit.md) | jq's walks into values run on a heap stack and stop at jq's depth limit | Accepted | 2026-12-26 |
| [0477](ADR-0477-snip-disk-converts-a-float-to-an-integer-as-gdu-does-on-the-processor-it-runs-on.md) | snip disk converts a float to an integer as gdu does on the processor it runs on | Accepted | 2026-12-26 |
| [0473](ADR-0473-snip-search-reads-writes-and-passes-on-the-bytes-of-a-name-that-is-not-utf-8.md) | snip search reads, writes and passes on the bytes of a name that is not UTF-8 | Accepted | 2026-12-26 |
| [0479](ADR-0479-snip-find-a-walks-a-search-path-s-real-path-off-windows-and-follows-links-to-tell-a-directory.md) | snip find -a walks a search path's real path off Windows, and follows links to tell a directory | Accepted | 2026-12-26 |
| [0481](ADR-0481-snip-data-refuses-a-name-or-command-read-from-a-file-that-is-not-utf-8.md) | snip data refuses a name or command that is not UTF-8 when it was read from a file | Accepted | 2026-12-26 |
| [0478](ADR-0478-a-changed-jq-array-or-object-shares-what-did-not-change-with-the-one-it-came-from.md) | A changed jq array or object shares what did not change with the one it came from | Accepted | 2026-12-26 |
| [0480](ADR-0480-through-the-net-api-no-command-starts-a-program-whose-end-it-could-not-see-while-the-caller-ignores-sigchld.md) | Through the .NET API no command starts a program whose end it could not see while the caller ignores SIGCHLD | Accepted | 2026-12-26 |
| [0485](ADR-0485-the-snip-executable-writes-a-windows-console-as-utf-16-with-writeconsolew.md) | The snip executable writes a Windows console as UTF-16 with WriteConsoleW | Accepted | 2026-12-26 |
| [0484](ADR-0484-snip-fuzzy-reads-a-delimiter-expression-as-go-does-with-the-shared-go-machine.md) | snip fuzzy reads a --delimiter expression as Go does, with the shared Go machine | Accepted | 2026-12-26 |
| [0490](ADR-0490-adding-a-short-array-or-object-to-a-long-one-shares-the-long-one-s-members.md) | Adding a short jq array or object to a long one shares the long one's members | Accepted | 2026-12-26 |
| [0495](ADR-0495-snip-find-simulates-what-dotnets-linear-engine-refuses-or-gets-wrong.md) | snip find simulates what .NET's linear engine refuses or gets wrong, with the simulation snip search has | Accepted | 2026-12-26 |
| [0483](ADR-0483-the-rewriting-of-lazy-repetitions-is-shared-and-snip-csv-uses-it.md) | The rewriting of lazy repetitions of what can match no text is shared, and snip csv uses it | Accepted | 2026-12-26 |
| [0489](ADR-0489-snip-find-walks-the-real-path-of-a-search-path-with-a-parent-component-off-windows.md) | snip find walks the real path of a search path with .. off Windows, and shows it as given | Accepted | 2026-12-26 |
| [0486](ADR-0486-snip-find-refuses-a-pattern-past-fd-s-size-limit-before-it-is-compiled.md) | snip find refuses a pattern past fd's size limit before it is compiled | Accepted | 2026-12-26 |
| [0492](ADR-0492-snip-data-reads-a-zone-s-abbreviation-from-its-tz-database-file.md) | snip data reads a zone's abbreviation from its tz database file | Accepted | 2026-12-26 |
| [0498](ADR-0498-snip-data-reads-the-time-zone-database-zoneinfo-or-goroot-names.md) | snip data reads the time-zone database ZONEINFO or GOROOT names | Accepted | 2026-12-26 |
| [0493](ADR-0493-snip-list-makes-a-windows-path-absolute-from-its-text-as-eza-does.md) | snip list makes a Windows path absolute from its text, as eza does | Accepted | 2026-12-26 |
| [0491](ADR-0491-the-net-api-and-the-mcp-server-refuse-what-the-snip-executable-refuses-for-not-being-utf-8.md) | The .NET API and the MCP server refuse what the snip executable refuses for not being UTF-8 | Accepted | 2026-12-26 |
| [0494](ADR-0494-snip-search-resolves-a-path-up-to-its-last-parent-component.md) | snip search resolves a search path up to its last .. off Windows, and shows it as given | Accepted | 2026-12-26 |
| [0496](ADR-0496-snip-find-leaves-out-excluded-entries-in-its-own-visitor-and-reads-each-ignore-file-once.md) | snip find leaves out -E and --ignore-contain entries in its own visitor, and reads each --ignore-file once | Accepted | 2026-12-26 |
| [0500](ADR-0500-snip-find-keeps-the-first-results-in-name-order-under-a-limit-and-ignores-max-buffer-time.md) | snip find keeps the first results in name order under a limit, and only checks --max-buffer-time | Accepted | 2026-12-27 |
| [0501](ADR-0501-snip-find-ignores-case-with-the-table-of-letters-snip-search-has.md) | snip find ignores case with the table of letters snip search has | Accepted | 2026-12-27 |
| [0502](ADR-0502-snip-find-gives-its-base-directory-to-what-needs-it-instead-of-changing-the-working-directory.md) | snip find gives its -C base directory to what needs it instead of changing the working directory | Accepted | 2026-12-27 |
| [0505](ADR-0505-snip-find-takes-the-ls-of-list-details-only-from-a-directory-path-gives-in-full.md) | snip find takes the ls of -l only from a directory PATH gives in full | Accepted | 2026-12-27 |
| [0506](ADR-0506-a-program-snip-find-starts-is-given-snips-terminal-where-fds-sees-one.md) | A program snip find starts is given snip's terminal where fd's sees one | Accepted | 2026-12-27 |
| [0508](ADR-0508-snip-data-waits-for-no-thread-of-the-pool-while-a-command-runs.md) | snip data waits for no thread of the pool while a command runs | Accepted | 2026-12-27 |
| [0513](ADR-0513-snip-data-holds-each-command-it-starts-on-windows-in-a-job-object-and-stops-the-job.md) | snip data holds each command it starts on Windows in a job object, and stops the job | Accepted | 2026-12-27 |
| [0511](ADR-0511-seqgen-stops-a-batch-after-head-is-done-and-one-more-for-each-verb-between.md) | seqgen stops a batch after head is done, and one more for each verb between | Accepted | 2026-12-27 |
| [0514](ADR-0514-on-windows-snip-fuzzy-ends-a-cancelled-command-as-fzf-does-the-shell-alone-or-ctrl-break-to-its-group.md) | On Windows snip fuzzy ends a cancelled command as fzf does: the shell alone, or CTRL_BREAK to its group | Accepted | 2026-12-27 |
| [0520](ADR-0520-snip-list-groups-a-size-s-thousands-on-windows-only-as-eza-s-builds-do.md) | snip list groups a size's thousands on Windows only, as eza's builds do | Accepted | 2026-12-27 |
| [0518](ADR-0518-a-caller-says-whether-a-backslash-beside-a-globs-double-star-separates.md) | A caller says whether a backslash beside a glob's ** separates | Accepted | 2026-12-27 |
| [0521](ADR-0521-snip-disk-x-leaves-out-directories-on-another-device-and-keeps-mounts-of-the-roots-own.md) | snip disk -x leaves out directories on another device, and keeps mounts of the root's own | Accepted | 2026-12-27 |
| [0522](ADR-0522-the-command-catalogue-makes-a-command-when-more-than-its-name-is-asked-of-it.md) | The command catalogue makes a command when more than its name is asked of it | Accepted | 2026-12-27 |
| [0525](ADR-0525-snip-json-reads-zone-files-and-tz-strings-for-local-time-on-linux-and-macos.md) | snip json reads zone files and TZ strings for local time on Linux and macOS | Accepted | 2026-12-27 |
| [0527](ADR-0527-snip-csv-reads-pythonioencoding-as-python-and-csvkit-each-do.md) | snip csv reads PYTHONIOENCODING as Python and csvkit each do | Accepted | 2026-12-27 |
| [0519](ADR-0519-snip-search-s-printer-looks-for-matches-with-the-buffer-before-a-line-in-view.md) | snip search's printer looks for matches with the buffer before a line in view, as ripgrep's does | Accepted | 2026-12-27 |
| [0532](ADR-0532-snip-disk-s-y-key-runs-gdus-clipboard-program-and-refuses-a-path-with-control-characters.md) | snip disk's y key runs gdu's clipboard program and refuses a path with control characters | Accepted | 2026-12-27 |
| [0526](ADR-0526-snip-data-reads-and-writes-dcf-as-mlr-does-clearsigned-input-included.md) | snip data reads and writes DCF as mlr does, clearsigned input included | Accepted | 2026-12-27 |
| [0530](ADR-0530-snip-data-s-json-errors-follow-mlr-s-message-by-message-from-the-text-snip-already-writes.md) | snip data's JSON errors follow mlr's, message by message, from the text snip already writes | Accepted | 2026-12-27 |
| [0524](ADR-0524-snip-disk-s-terminal-ui-ends-by-itself-on-a-signal-and-on-a-lost-terminal.md) | snip disk's terminal UI ends by itself on a signal, and on a lost terminal | Accepted | 2026-12-27 |
| [0533](ADR-0533-snip-csv-decodes-the-bytes-of-a-utf-8-standard-input-reader-with-e.md) | snip csv decodes the bytes of a UTF-8 standard input reader with -e | Accepted | 2026-12-27 |
| [0535](ADR-0535-snip-view-ports-bat-s-builtin-pager-from-minus.md) | snip view ports bat's builtin pager from minus | Accepted | 2026-12-27 |
| [0537](ADR-0537-a-screen-frame-carries-the-preview-s-graphics-and-the-writer-sends-them-when-they-change.md) | A screen frame carries the preview's graphics, and the writer sends them when they change | Accepted | 2026-12-27 |
| [0536](ADR-0536-snip-search-p-backtracks-through-a-pattern-itself-when-dotnet-cannot-match-it-as-pcre2-does.md) | snip search -P backtracks through a pattern itself when .NET cannot match it as PCRE2 does | Accepted | 2026-12-27 |
| [0539](ADR-0539-snip-view-reads-the-macos-appearance-with-its-own-bounded-property-list-readers.md) | snip view reads the macOS appearance with its own bounded property list readers | Accepted | 2026-12-27 |
| [0543](ADR-0543-the-terminal-s-pixel-height-is-read-with-tiocgwinsz-and-sizes-a-sixel-image-in-fzf-s-preview.md) | The terminal's pixel height is read with TIOCGWINSZ, and sizes a Sixel image in fzf's preview | Accepted | 2026-12-27 |
| [0538](ADR-0538-snip-fuzzy-opens-fzfs-popup-by-running-itself-again-in-tmux-or-zellij.md) | snip fuzzy opens fzf's popup by running itself again in tmux or Zellij | Accepted | 2026-12-27 |
| [0548](ADR-0548-snip-disk-s-export-key-writes-the-name-its-dialog-shows.md) | snip disk's export key writes the name its dialog shows | Accepted | 2026-12-27 |
| [0544](ADR-0544-one-unixspawn-in-shared-programstart-calls-posix-spawn-for-every-port.md) | One UnixSpawn in Shared/ProgramStart calls posix_spawn for every port | Accepted | 2026-12-27 |
| [0551](ADR-0551-snip-data-s-json-help-is-mlr-s-catalogue-copied-and-printed-whole.md) | snip data's JSON help is mlr's catalogue, copied and printed whole | Accepted | 2026-12-27 |
| [0552](ADR-0552-snip-list-reads-the-birth-time-on-linux-with-the-c-library-s-statx.md) | snip list reads the birth time on Linux with the C library's statx | Accepted | 2026-12-27 |
| [0554](ADR-0554-snip-search-p-takes-script-runs-and-the-options-j-a-and-r-as-rg-was-measured-to.md) | snip search -P takes script runs and the options J, a and r as rg was measured to | Accepted | 2026-12-27 |
| [0545](ADR-0545-snip-disk-moves-to-the-trash-as-gdu-does-and-never-removes-what-it-did-not-put-there.md) | snip disk moves to the trash as gdu does, and never removes what it did not put there | Accepted | 2026-12-27 |
| [0557](ADR-0557-fd-s-and-bat-s-programs-start-on-windows-with-createprocessw-and-an-application-name.md) | fd's and bat's programs start on Windows with CreateProcessW and an application name | Accepted | 2026-12-27 |
| [0561](ADR-0561-snip-disk-s-terminal-ui-is-compared-with-gdu-on-linux-under-script-too.md) | snip disk's terminal UI is compared with gdu on Linux under script too | Accepted | 2026-12-27 |
| [0559](ADR-0559-snip-disk-reads-the-mouse-as-tcell-does-and-acts-on-it-as-gdu-does.md) | snip disk reads the mouse as tcell does and acts on it as gdu does | Accepted | 2026-12-27 |
| [0558](ADR-0558-zstd-is-decoded-by-hand-from-rfc-8878-with-mlr-s-512-mib-window-limit.md) | Zstandard is decoded by hand from RFC 8878, with mlr's 512 MiB window limit | Accepted | 2026-12-27 |
| [0564](ADR-0564-the-bsd-script-of-macos-gets-a-fifo-that-never-ends-as-its-input.md) | The BSD script of macOS gets a FIFO that never ends as its input | Superseded by ADR-0570 | 2026-12-27 |
| [0560](ADR-0560-snip-disk-previews-a-copy-of-what-its-scan-has-finished.md) | snip disk previews a copy of what its scan has finished | Accepted | 2026-12-27 |
| [0562](ADR-0562-snip-search-p-takes-grapheme-clusters-and-extended-classes-as-rg-was-measured-to.md) | snip search -P takes grapheme clusters and extended classes as rg was measured to | Accepted | 2026-12-27 |
| [0563](ADR-0563-on-linux-and-macos-fd-rg-bat-fzf-and-gdu-start-every-program-with-unixspawn.md) | On Linux and macOS fd, rg, bat, fzf and gdu start every program with UnixSpawn | Accepted | 2026-12-27 |
| [0565](ADR-0565-snip-disk-reads-gdus-badger-database-whole-and-writes-it-as-the-logs-badger-replays.md) | snip disk reads gdu's badger database whole and writes it as the logs badger replays | Accepted | 2026-12-27 |
| [0567](ADR-0567-fzf-s-and-gdu-s-programs-start-on-windows-with-go-s-command-line.md) | fzf's and gdu's programs start on Windows with Go's command line | Accepted | 2026-12-27 |
| [0566](ADR-0566-snip-search-marks-the-stray-continuation-bytes-that-rg-s-word-boundaries-read-past.md) | snip search marks the stray continuation bytes that rg's word boundaries read past | Accepted | 2026-12-27 |
| [0569](ADR-0569-rg-s-and-mlr-s-programs-start-on-windows-with-the-path-apart-from-the-command-line.md) | rg's and mlr's programs start on Windows with the path apart from the command line | Accepted | 2026-12-27 |
| [0571](ADR-0571-snip-json-keeps-the-name-localtime-last-gave-as-macos-jq-was-measured-to.md) | snip json keeps the name localtime last gave, as macOS jq was measured to | Accepted | 2026-12-28 |
| [0570](ADR-0570-the-bsd-script-of-macos-reads-a-pipe-from-a-cat-that-ends-after-it.md) | The BSD script of macOS reads a pipe from a cat that ends after it | Accepted | 2026-12-28 |
| [0572](ADR-0572-the-created-time-comparisons-of-snip-list-use-eza-s-gnu-build-on-linux.md) | The created-time comparisons of snip list use eza's gnu build on Linux x86_64 | Accepted | 2026-12-28 |
| [0576](ADR-0576-two-miller-comparisons-run-mlr-on-one-processor-where-its-answer-is-fixed.md) | Two Miller comparisons run mlr on one processor, where its answer is fixed | Accepted | 2026-12-28 |
| [0577](ADR-0577-the-garbage-collector-ends-a-call-s-worker-at-its-first-failed-allocation.md) | The garbage collector ends a call's worker at its first failed allocation | Accepted | 2026-12-28 |
| [0578](ADR-0578-a-numbered-release-is-tagged-only-after-defender-passes-its-windows-build.md) | A numbered release is tagged only after Defender passes its Windows build | Accepted | 2026-12-28 |
| [0580](ADR-0580-a-macos-worker-is-started-with-its-heap-limit-and-no-mcp-call-outlasts-two-hours.md) | A macOS worker is started with its heap limit, and no MCP call outlasts two hours | Accepted | 2026-12-29 |
| [0581](ADR-0581-the-net-api-takes-a-given-standard-input-as-piped-even-when-it-is-empty.md) | The .NET API takes a given standard input as piped, even when it is empty | Accepted | 2026-12-29 |
| [0582](ADR-0582-the-mcp-server-takes-a-given-standard-input-as-piped-even-when-it-is-empty.md) | The MCP server takes a given standard input as piped, even when it is empty | Accepted | 2026-12-29 |
| [0583](ADR-0583-list-takes-no-standard-input-from-a-host-as-a-terminal.md) | list takes no standard input from a host as a terminal | Accepted | 2026-12-29 |
| [0584](ADR-0584-fuzzy-and-csv-take-no-standard-input-from-a-host-as-a-terminal.md) | fuzzy and csv take no standard input from a host as a terminal | Accepted | 2026-12-29 |
| [0585](ADR-0585-a-run-of-mlr-that-reports-the-quote-before-the-wrong-row-is-repeated.md) | A run of mlr that reports the quote and not the wrong row is repeated | Accepted | 2026-12-29 |
| [0586](ADR-0586-miller-comparisons-that-mlr-answers-by-timing-repeat-a-known-other-answer.md) | A Miller comparison that mlr answers by timing repeats a run that gave a known other answer | Accepted | 2026-12-29 |
| [0587](ADR-0587-snipclient-throws-for-every-cancelled-run-and-four-ports-stop-their-reads.md) | SnipClient throws for every cancelled run, and csvkit, duff, eza and ripgrep stop their reads | Accepted | 2026-12-29 |
| [0589](ADR-0589-a-cancelled-csv-stops-reading-its-files-and-list-code-stops-counting.md) | A cancelled csv stops reading its files and saves no database, and list --code stops counting | Accepted | 2026-12-29 |
| [0588](ADR-0588-snipclient-runs-each-command-on-a-thread-of-its-own.md) | SnipClient runs each command on a thread of its own | Accepted | 2026-12-29 |
| [0590](ADR-0590-snip-diff-is-ported-without-reading-diffutils-source-against-gnu-diff-3-12.md) | snip diff is ported without reading diffutils' source, against GNU diff 3.12 | Accepted | 2026-12-30 |
| [0591](ADR-0591-snip-diff-chooses-hunks-by-rules-measured-from-the-pinned-diff.md) | snip diff chooses hunks by rules measured from the pinned diff | Accepted | 2026-12-30 |
| [0592](ADR-0592-snip-diff-walks-directories-as-the-pinned-diff-was-measured-to.md) | snip diff walks directories and ignores differences as the pinned diff was measured to | Accepted | 2026-12-30 |
| [0593](ADR-0593-snip-diff-s-further-options-follow-the-pinned-diff-except-in-one-defect.md) | snip diff's further options follow the pinned diff, except in one defect and in how -t counts wide characters | Accepted | 2026-12-30 |
| [0594](ADR-0594-snip-diff-s-side-by-side-columns-follow-the-pinned-diff-up-to-a-million-columns.md) | snip diff's side by side columns follow the pinned diff, up to a width of a million columns | Accepted | 2026-12-30 |
| [0595](ADR-0595-snip-diff-s-colours-and-formats-follow-the-pinned-diff-with-their-padding-bounded.md) | snip diff's colours and formats follow the pinned diff, with their padding, nesting and palette bounded | Accepted | 2026-12-30 |
| [0596](ADR-0596-snip-diff-answers-help-and-version-in-snip-s-own-words.md) | snip diff answers --help and --version in Snip's own words | Accepted | 2026-12-31 |
| [0597](ADR-0597-snip-diff-paginates-through-usr-bin-pr-compares-links-as-the-pinned-diff-does-and-refuses-speed-large-files.md) | snip diff paginates through /usr/bin/pr, compares links as the pinned diff does, and refuses --speed-large-files | Accepted | 2026-12-31 |
| [0598](ADR-0598-output-that-cannot-be-written-ends-each-command-as-its-upstream-ends.md) | Standard output that cannot be written ends each command as its upstream ends | Accepted | 2026-12-31 |

| [0599](ADR-0599-snip-search-reports-output-it-cannot-write-against-the-file-as-rg-does.md) | snip search reports output it cannot write against the file, as rg does | Accepted | 2026-12-31 |
| [0600](ADR-0600-snip-json-runs-jq-s-test-files-and-writes-its-self-test-headings-without-running-them.md) | snip json runs jq's test files, and writes its self-test headings without running them | Accepted | 2027-01-01 |
| [0601](ADR-0601-snip-fuzzy-s-threads-bench-ambidouble-and-tty-options.md) | snip fuzzy's --threads, --bench, --ambidouble and tty options | Accepted | 2027-01-01 |
| [0602](ADR-0602-snip-mcp-is-switched-off-by-one-file-and-goes-off-line-when-no-worker-starts.md) | snip-mcp is switched off by one file, and goes off line when no worker starts | Accepted | 2027-01-01 |
| [0603](ADR-0603-the-audit-guard-is-an-exception-to-the-compatibility-standard.md) | The audit guard is an exception to the compatibility standard | Accepted | 2027-01-01 |
| [0604](ADR-0604-snip-archive-is-ported-from-libarchive-3-8.md) | `snip archive` is ported from libarchive 3.8, which is BSD-licensed | Accepted | 2027-01-02 |
