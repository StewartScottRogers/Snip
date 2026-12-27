# Snip.UnixPaths.UnitLibrary

Paths of Linux and macOS by their bytes, which need not be UTF-8 (ADR-0423). Shared by `snip disk`, `snip find` and `snip list`; `Snip.StandardStreams` writes them (ADR-0454).

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

- `PathBytes` holds a byte that is not UTF-8 as the lone surrogate 0xDC00 above it. Never give such a text to a .NET file function: .NET
  would reach the file named with U+FFFD. `ReplacementTextOf` is for showing a name, never for opening it.
- `UnixFiles` runs only off Windows, through the .NET runtime's own wrappers of the C library, and is excluded from coverage; `PathFiles` is
  the same for both kinds of system. Every call here only reads.
- `ProcessArguments` looks at the process's command line only in the `snip` executable. A command opts in for the paths it opens by
  their bytes and for nothing else. When the two readings do not agree one to one the arguments stay as they are: a path that is not found is better than
  another file. Never loosen that.
- `UnreadableNameRefusal` lists the commands that open by bytes. The three hosts refuse every other one for text that is not UTF-8 (ADR-0491).
- A `[DataRow]` cannot hold a lone surrogate: the compiler stores attribute texts as UTF-8. Give the bytes instead.
- On Windows a name may hold half a surrogate pair of its own, so callers there never read one as a byte.
