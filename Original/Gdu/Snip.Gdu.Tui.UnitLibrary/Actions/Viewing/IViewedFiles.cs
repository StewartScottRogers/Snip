using Snip.UnixPaths;

namespace Snip.Gdu.Tui.Actions.Viewing;

/// <summary>The disk the viewer reads files from. Files are only ever opened for reading.</summary>
internal interface IViewedFiles
{
    /// <summary>Opens the regular file at a path, following links. Anything else is left unopened, since a pipe may wait for ever.</summary>
    /// <param name="path">The path the listing gives, as <see cref="PathBytes"/> has it off Windows.</param>
    ViewedFileOpening Open(string path);

    /// <summary>The system's reason for a failed read of a file this opened, in Go's words.</summary>
    /// <param name="failure">What .NET raised.</param>
    string ReasonOf(Exception failure);
}
