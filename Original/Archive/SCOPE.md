# What `snip archive` takes of bsdtar (libarchive 3.8)

The scope is Snippy's ADR-0014 and the options decided after it (2027-01-02). The list of read-side options was checked
against `tar/bsdtar.1` of libarchive v3.8. Nothing below is built yet.

## Taken

| What | Options |
|---|---|
| List and write out | `-t`; `-x` only with `-O`; `-v`; `-f FILE` or standard input |
| Choosing members | operands, `--include`, `--exclude`, `-X`, `-T`, `--null`, `-q`, `-n` |
| Names | `--strip-components`, `--numeric-owner` |
| Reading | `-z`, `--ignore-zeros`, `-B` and `-b` (accepted, no effect) |
| Perhaps | `--exclude-vcs`, if measuring shows that it filters a listing |
| Text | `--help`, `--version` (Snip's own) |
| Formats | tar, gzipped tar, zip |

## Refused by name

| What | Why |
|---|---|
| `-c`, `-r`, `-u`, and `-x` without `-O` | They write files |
| bzip2, xz, zstd, lz4, lzma, lzop, lrzip, compress; 7z, rar, cpio, ISO | .NET reads none without a new dependency or a port |
| Encrypted zip members, `--passphrase` | .NET cannot read them |
| `--options`, `-P`, `-C`, `-S` | They tune format modules or serve unpacking to disk |
| `-w`, `--use-compress-program` | One opens the terminal, the other starts a program |
| `-s`, ownership and permission options | They serve writing or unpacking |
| `--newer`, `--older` and their families | The manual gives them to `-c`, `-r` and `-u` only |
