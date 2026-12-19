# ADR-0158 — snip fuzzy --bash, --zsh, --fish and --nushell print fzf's scripts verbatim

- **Status:** Accepted
- **Date:** 2026-12-18
- **Decided by:** Claude under Stewart's delegation (BL-160)

## Context

fzf 0.76.0 embeds its shell integration (key bindings and completion) and prints it for `--bash`,
`--zsh`, `--fish` and `--nushell`, for use as `eval "$(fzf --bash)"`. Each script is two files
between `### key-bindings.<ext> ###` and `### end: completion.<ext> ###` lines, and every
command in them runs `fzf`. fzf is MIT licensed (ADR-0003).

Measured with the pinned release, standard output a file and standard input empty:

| Option | Bytes | LF lines | SHA-256 |
|---|---|---|---|
| `--bash` | 29,083 | 941 | `9f7acbb3df07a7bf03a61cd5a74e57c45c3f18158850f263df855e2bf10bdb4f` |
| `--zsh` | 24,114 | 684 | `89071cae065b2dcd239e92ba0c5dbf7f257623dd6b98c121a309b38f0abcb99a` |
| `--fish` | 19,153 | 510 | `0d40fb7daf2a054de2332257399a0e0a5f69a7812a3f71fcc518a65100065c14` |
| `--nushell` | 30,809 | 717 | `862f608a8fffb5701bde1130885282db2fbc3fe0dc3edc7f8c04375f7acef777` |

`fzf-0.76.0-windows_amd64` and `fzf-0.76.0-linux_amd64` (under WSL Ubuntu) print identical bytes,
nothing on standard error, exit 0; there are no carriage returns. The last of `--version`,
`--help`, `--man` and the four shell options wins (`--bash --zsh` prints zsh's, `--zsh --help`
the help, `--man --bash` bash's); a shell option wins over `-f`, before or after it; options
from `FZF_DEFAULT_OPTS` take part (`FZF_DEFAULT_OPTS=--zsh fzf --fish` prints fish's); an
unknown option still fails first (`--bash --nope`: `unknown option: --nope`, exit 2).

## Decision

`snip fuzzy --bash` (and the other three) prints fzf's script byte for byte, embedded as
`FzfShellScripts`, and exits 0, on every platform; the bytes do not differ by OS, so there is
nothing to choose. The scripts are printed verbatim, still calling `fzf` rather than
`snip fuzzy`: matching the upstream's bytes is the default (ADR-0002), and the script is fzf's
interface to the shell. Rewriting it to call `snip fuzzy` would need the interactive finder,
which snip does not have yet. The last-wins rule is the one `Snip.Fzf.Options` already models;
`FzfCommand` answers a shell option after `--help`, `--version` and `--man`, before filter mode.

## Consequences

- `snip fuzzy --bash` and the rest match `fzf --bash` and the rest byte for byte on every platform.
- A user who evals the script needs `fzf` on the path for the bindings to work, as with fzf's.
- A later fzf release changes the scripts; re-measuring them is part of moving the pin.
