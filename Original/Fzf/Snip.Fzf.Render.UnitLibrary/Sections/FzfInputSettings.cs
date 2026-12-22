using Snip.Fzf.Options;

namespace Snip.Fzf.Render.Sections;

/// <summary>The options <see cref="FzfInputPainter"/> draws the input line with.</summary>
public sealed record FzfInputSettings
{
    private const string DefaultPrompt = "> ";

    /// <summary>fzf's defaults: the prompt <c>&gt; </c> and no ghost text.</summary>
    public static FzfInputSettings Default { get; } = new();

    /// <summary>The prompt (<c>--prompt</c>), colour codes included; only its first line is drawn.</summary>
    public string Prompt { get; init; } = DefaultPrompt;

    /// <summary>The text shown while the query is empty (<c>--ghost</c>).</summary>
    public string Ghost { get; init; } = string.Empty;

    /// <summary>The settings the options leave.</summary>
    /// <param name="options">The parsed options.</param>
    /// <returns>The settings.</returns>
    public static FzfInputSettings From(FzfOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return new FzfInputSettings
        {
            Prompt = options.InteractiveSettings.GetValueOrDefault("prompt") ?? DefaultPrompt,
            Ghost = options.InteractiveSettings.GetValueOrDefault("ghost") ?? string.Empty,
        };
    }
}
