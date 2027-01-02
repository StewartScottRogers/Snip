# What Snip is, at more length

Moved here from the repository's `README.md`, which keeps the short version.

Every day you go looking for something small in something large: one file in a deep folder tree,
one line in a long log, one value in a heavy JSON document, a few columns in a wide spreadsheet.
Snip is a single command line, written in C# on .NET 10, for making that cut cleanly. Point it at
a folder, a file or a stream of data, and it snips out exactly the part you asked for. The source
is never changed, split or sent anywhere: Snip reads, cuts and prints, and it never touches the
network.

Snip doesn't invent a new way of doing this. Each subcommand ports a tool people already trust,
with the same options, the same output bytes and the same exit codes, so a script can't tell the
difference.

## What each command ports

| Command | Ports | Upstream |
| --- | --- | --- |
| `snip find` | fd | [sharkdp/fd](https://github.com/sharkdp/fd) |
| `snip search` | ripgrep | [BurntSushi/ripgrep](https://github.com/BurntSushi/ripgrep) |
| `snip fuzzy` | fzf | [junegunn/fzf](https://github.com/junegunn/fzf) |
| `snip duplicates` | duff | [elmindreda/duff](https://github.com/elmindreda/duff) |
| `snip disk` | gdu | [dundee/gdu](https://github.com/dundee/gdu) |
| `snip list` | eza | [eza-community/eza](https://github.com/eza-community/eza) |
| `snip view` | bat | [sharkdp/bat](https://github.com/sharkdp/bat) |
| `snip csv` | csvkit | [wireservice/csvkit](https://github.com/wireservice/csvkit) |
| `snip json` | jq | [jqlang/jq](https://github.com/jqlang/jq) |
| `snip data` | Miller | [johnkerl/miller](https://github.com/johnkerl/miller) |
| `snip diff` | GNU diff | [GNU diffutils](https://www.gnu.org/software/diffutils/), independently implemented: its source is not used |

The versions each port is measured against are pinned in [`UpstreamVersions.json`](../UpstreamVersions.json).

## What Snip could snip next

Anything that holds what you need inside something larger is a candidate, so long as the cut is
local and the source is left as it was:

- **More formats:** YAML, TOML, XML and HTML, cut by query the way `snip json` cuts JSON
- **Archives:** the files inside a zip or tar, listed and read without unpacking them all
- **More of diff:** GNU diff's remaining option, `--speed-large-files`
- **Code:** the functions, symbols or line counts inside a source tree
- **Bytes:** the exact range of a binary file, shown as hex

Each new snip would follow the same rules: port a trusted tool, match it byte for byte, keep the
source untouched, and stay off the network, which is the job of Snip's sibling, Surly.
