using System.Globalization;
using System.Text.RegularExpressions;

namespace Snip.Fzf.Process.Templates;

/// <summary>
/// Replaces fzf's placeholders in a command template, translated from <c>replacePlaceholder</c> in fzf
/// 0.76.0's <c>src/terminal.go</c> (MIT): <c>{}</c>, <c>{+}</c>, <c>{*}</c>, <c>{q}</c>, <c>{q:1..2}</c>,
/// <c>{n}</c>, field expressions (<c>{1}</c>, <c>{-1}</c>, <c>{2..4}</c>, <c>{..2}</c>, <c>{1,3}</c>),
/// the flags <c>+ * s n f r</c>, <c>{fzf:query}</c>, <c>{fzf:action}</c>, <c>{fzf:prompt}</c> and
/// <c>\{...}</c> escapes. Each inserted value is quoted for the shell unless raw, a number or a file path.
/// </summary>
/// <param name="settings">The options that decide the expansion.</param>
/// <param name="temporaryFiles">Where the <c>f</c> flag writes its files.</param>
public sealed class FzfPlaceholderExpander(FzfPlaceholderSettings settings, IFzfTemporaryFileStore temporaryFiles)
{
    /// <summary>What fzf inserts for <c>{n}</c> when nothing matches, whatever the shell.</summary>
    private const string NoIndex = "''";

    /// <summary>Expands <paramref name="template"/> as fzf does before <c>execute</c>, <c>become</c>, a preview or a transform.</summary>
    /// <param name="template">The command template.</param>
    /// <param name="forcePlus">Whether every item placeholder reads the marked items, as fzf's <c>forcePlus</c>.</param>
    /// <param name="state">The finder's state.</param>
    /// <returns>The command; dispose it once the command ends to delete its temporary files.</returns>
    public FzfExpandedCommand Expand(string template, bool forcePlus, IFzfPlaceholderState state)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(state);
        return this.Replace(template, forcePlus, state, FzfPlaceholderItemLists.For(template, forcePlus, state));
    }

    /// <summary>Expands <paramref name="template"/> with no items, as fzf does for its initial command (<c>replacePlaceholderInInitialCommand</c>).</summary>
    /// <param name="template">The command template.</param>
    /// <param name="state">The finder's state; only the query, prompt and last action are read.</param>
    /// <returns>The command; dispose it once the command ends to delete its temporary files.</returns>
    public FzfExpandedCommand ExpandWithoutItems(string template, IFzfPlaceholderState state)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(state);
        return this.Replace(template, false, state, FzfPlaceholderItemLists.Empty(true));
    }

    private FzfExpandedCommand Replace(string template, bool forcePlus, IFzfPlaceholderState state, FzfPlaceholderItemLists lists)
    {
        List<string> files = [];
        Expansion expansion = new(settings, temporaryFiles, forcePlus, state, lists, files);
        string command = FzfPlaceholder.Pattern.Replace(template, match => expansion.Replace(FzfPlaceholder.Parse(match.Value)));
        return new FzfExpandedCommand(command, lists.IsValid, files, temporaryFiles);
    }

    private sealed class Expansion(FzfPlaceholderSettings settings, IFzfTemporaryFileStore store, bool forcePlus, IFzfPlaceholderState state, FzfPlaceholderItemLists lists, List<string> files)
    {
        public string Replace(FzfPlaceholder placeholder) =>
            placeholder.Escaped ? placeholder.Body : this.ReplaceNamed(placeholder.Body) ?? this.ReplaceExpression(placeholder);

        private string? ReplaceNamed(string body) => body switch
        {
            "{q}" or "{fzf:query}" => this.Quote(state.Query),
            "{fzf:action}" => state.LastActionName,
            "{fzf:prompt}" => this.Quote(state.Prompt),
            _ => null,
        };

        private string ReplaceExpression(FzfPlaceholder placeholder)
        {
            if (placeholder.Body == "{}")
            {
                return this.ForItems(placeholder.Flags, item => this.WholeItem(item, placeholder.Flags));
            }

            return placeholder.Body.StartsWith("{q:", StringComparison.Ordinal) ? this.QueryFields(placeholder) : this.ItemFields(placeholder);
        }

        private string QueryFields(FzfPlaceholder placeholder)
        {
            IReadOnlyList<FzfFieldRange>? ranges = FzfFieldRange.ParseList(placeholder.Body[3..^1]);
            if (ranges is null)
            {
                return placeholder.Body;
            }

            string text = FzfFieldText.Pick(state.Query, FzfPlaceholderDelimiter.Awk, ranges);
            return this.Quote(placeholder.Flags.HasFlag(FzfPlaceholderFlags.PreserveSpace) ? text : text.Trim());
        }

        private string ItemFields(FzfPlaceholder placeholder)
        {
            IReadOnlyList<FzfFieldRange>? ranges = FzfFieldRange.ParseList(placeholder.Body[1..^1]);
            return ranges is null ? placeholder.Body : this.ForItems(placeholder.Flags, item => this.Fields(item, ranges, placeholder.Flags));
        }

        private string WholeItem(IFzfPlaceholderItem item, FzfPlaceholderFlags flags)
        {
            if (flags.HasFlag(FzfPlaceholderFlags.Number))
            {
                return item.Index == int.MinValue ? NoIndex : item.Index.ToString(CultureInfo.InvariantCulture);
            }

            string text = item.AsString(settings.StripAnsi);
            return IsUnquoted(flags) ? text : this.Quote(text);
        }

        private string Fields(IFzfPlaceholderItem item, IReadOnlyList<FzfFieldRange> ranges, FzfPlaceholderFlags flags)
        {
            string picked = FzfFieldText.Pick(item.AsString(settings.StripAnsi), settings.Delimiter, ranges);
            string text = FzfFieldText.StripLastDelimiter(picked, settings.Delimiter);
            text = flags.HasFlag(FzfPlaceholderFlags.PreserveSpace) ? text : text.Trim();
            return IsUnquoted(flags) ? text : this.Quote(text);
        }

        private string ForItems(FzfPlaceholderFlags flags, Func<IFzfPlaceholderItem, string> replace)
        {
            IEnumerable<string> values = this.ItemsFor(flags).Select(replace);
            if (!flags.HasFlag(FzfPlaceholderFlags.File))
            {
                return string.Join(' ', values);
            }

            string separator = settings.PrintSeparator;
            string path = store.Create(string.Join(separator, values) + separator);
            files.Add(path);
            return path;
        }

        private IReadOnlyList<IFzfPlaceholderItem> ItemsFor(FzfPlaceholderFlags flags)
        {
            if (flags.HasFlag(FzfPlaceholderFlags.Asterisk))
            {
                return lists.Matched;
            }

            return flags.HasFlag(FzfPlaceholderFlags.Plus) || forcePlus ? lists.Selected : lists.Current;
        }

        private string Quote(string text) => settings.Shell.Quote(text);

        private static bool IsUnquoted(FzfPlaceholderFlags flags) => (flags & (FzfPlaceholderFlags.File | FzfPlaceholderFlags.Raw)) != 0;
    }
}
