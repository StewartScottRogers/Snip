using System.Globalization;
using Snip.Fzf.Options;

namespace Snip.Fzf.Finder.Loop;

/// <summary>Reads the interactive options kept by name, where the last of an option and its <c>--no-</c> form wins.</summary>
internal static class FzfInteractiveOptions
{
    /// <summary>The state a pair of switches leaves.</summary>
    /// <param name="options">The parsed options.</param>
    /// <param name="on">The switch that turns it on.</param>
    /// <param name="off">The switch that turns it off.</param>
    /// <param name="defaultValue">The state without either.</param>
    /// <returns>The state.</returns>
    public static bool IsOn(FzfOptions options, string on, string off, bool defaultValue) =>
        options.InteractiveOrder.LastOrDefault(option => option.Key == on || option.Key == off).Key is string last ? last == on : defaultValue;

    /// <summary>The value an option leaves.</summary>
    /// <param name="options">The parsed options.</param>
    /// <param name="name">The option.</param>
    /// <param name="off">The switch that clears it.</param>
    /// <returns>The value, or <see langword="null"/> when it was not given or cleared after.</returns>
    public static string? ValueOf(FzfOptions options, string name, string off) =>
        IsOn(options, name, off, defaultValue: false) ? options.InteractiveSettings[name] : null;

    /// <summary>The number an option holds.</summary>
    /// <param name="options">The parsed options.</param>
    /// <param name="name">The option.</param>
    /// <param name="defaultValue">The number without it.</param>
    /// <returns>The number.</returns>
    public static int NumberOf(FzfOptions options, string name, int defaultValue) =>
        options.InteractiveSettings.GetValueOrDefault(name) is string number ? int.Parse(number, CultureInfo.InvariantCulture) : defaultValue;
}
