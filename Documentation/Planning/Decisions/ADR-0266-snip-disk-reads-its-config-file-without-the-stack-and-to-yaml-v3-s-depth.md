# ADR-0266: snip disk reads its config file without the stack, and to yaml.v3's depth

- Status: Accepted
- Date: 2026-12-23
- Decided by Claude under Stewart's delegation (BL-669)

## Context

The config file reader of ADR-0123 called itself for each collection inside another. 9,000 `[` or 3,000 block mappings ended
snip with a stack overflow, which .NET cannot catch, so one file ended the MCP server too. No option is needed for that:
`snip disk` reads `~/.config/gdu/gdu.yaml` or `~/.gdu.yaml`, and off Windows `/etc/gdu.yaml`, on every call, as gdu does.

gdu 6.0.0 was measured. yaml.v3 takes 10,000 block collections and 10,000 flow collections inside each other, counted apart,
and gives `yaml: line N: exceeded max depth of 10000` for one more. A sequence no deeper than its key is not counted.

## Decision

- **The open collections are on a heap stack**, in `GduYamlReader` for block style and in `GduYamlFlowReader` for flow style.
  Neither calls itself.
- **The limit and its message are yaml.v3's.** For a flow collection, N is its line. For a block collection, N is the line of the
  last key or item text before it, or its own line when that is line 1. No number is printed for line 1.
- **Work and memory grow with the file's size.** Moving past a `-` copies nothing, and folded lines are joined once.
- **Aliases stay plain text**, as ADR-0123 has it, so they expand to nothing.
- **Miller's YAML reader is not used here.** ADR-0004 forbids the reference. One reader in `Shared/` for both ports would close the
  gaps ADR-0123 lists, but it moves a library two ports depend on, so it is a task of its own.

## Consequences

- A file nested up to the limit reads as gdu reads it, and a deeper one is ignored with gdu's message while the run carries on.
- `GduYamlDepthTests` loads such files on a thread with a 256 KB stack, so a reader that calls itself again ends the test run.
- The gaps of ADR-0123 remain. Two more were measured: gdu refuses a key of more than 1,024 characters, and it folds a plain value
  that starts on the line after its key over the lines below, where this reader reports an error.
