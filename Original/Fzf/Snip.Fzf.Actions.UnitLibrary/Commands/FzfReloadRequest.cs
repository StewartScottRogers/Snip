using Snip.Fzf.Process.Templates;

namespace Snip.Fzf.Actions.Commands;

/// <summary>The command <c>reload</c> or <c>reload-sync</c> reads the candidates from.</summary>
/// <param name="Command">The command with its temporary files, which the finder disposes once the command has ended or will never run.</param>
/// <param name="IsSync">Whether the old items stay until the command ends (<c>reload-sync</c>).</param>
public sealed record FzfReloadRequest(FzfExpandedCommand Command, bool IsSync);
