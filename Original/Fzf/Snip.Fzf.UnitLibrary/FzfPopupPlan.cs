using System.Globalization;
using System.Text;
using Snip.Fzf.Options;
using Snip.Fzf.Options.Typed.Border;
using Snip.Fzf.Options.Typed.Sizes;
using Snip.Fzf.Terminal.Ansi;

namespace Snip.Fzf;

/// <summary>The program that shows a popup.</summary>
internal enum FzfMultiplexer
{
    /// <summary>tmux, by <c>display-popup</c>.</summary>
    Tmux,

    /// <summary>Zellij, by <c>run --floating</c>.</summary>
    Zellij,
}

/// <summary>
/// What fzf 0.76.0 asks of tmux or Zellij for <c>--tmux</c> and <c>--popup</c>, and the shell script the popup runs (its
/// <c>runTmux</c>, <c>runZellij</c>, <c>popupArgStr</c> and <c>runProxy</c>; MIT). Every word of the script that comes from the
/// arguments, the environment or a path is single-quoted, and nothing else reaches the shell.
/// </summary>
/// <param name="Multiplexer">The program that shows the popup.</param>
/// <param name="Popup">Where the popup is and how large.</param>
/// <param name="NativeBorder">Whether the popup draws its own border.</param>
/// <param name="FinderBorder">The finder's <c>--border</c> style.</param>
/// <param name="HasMargin">Whether <c>--margin</c> gave the finder one.</param>
/// <param name="Label">The border label without escape sequences.</param>
internal sealed record FzfPopupPlan(
    FzfMultiplexer Multiplexer, FzfPopup Popup, bool NativeBorder, FzfBorderStyle FinderBorder, bool HasMargin, string Label)
{
    /// <summary>
    /// Plans the popup the options ask for. A popup is wanted when <c>--tmux</c> or <c>--popup</c> comes after any
    /// <c>--height</c> and <c>TMUX</c> or <c>ZELLIJ</c> is set; tmux wins over Zellij.
    /// </summary>
    /// <param name="options">The parsed options.</param>
    /// <param name="readVariable">Reads an environment variable.</param>
    /// <returns>The plan, or <see langword="null"/> when the finder draws in the current terminal.</returns>
    public static FzfPopupPlan? For(FzfOptions options, Func<string, string?> readVariable)
    {
        FzfSizes sizes = FzfSizes.From(options);
        if (sizes.Popup is not { } popup || IsHeightAfterPopup(options) || MultiplexerIn(readVariable) is not { } multiplexer)
        {
            return null;
        }

        return For(options, sizes, popup, multiplexer);
    }

    /// <summary>Gives the arguments of the finder the popup runs: the run's own, with what fzf adds around them.</summary>
    /// <param name="arguments">The run's arguments.</param>
    /// <returns>The arguments, without <c>--proxy-script</c>.</returns>
    public IReadOnlyList<string> FinderArguments(IReadOnlyList<string> arguments)
    {
        List<string> result = ["--bind=ctrl-z:ignore"];
        if (NativeBorder && !HasMargin)
        {
            result.Add("--margin=0,1");
        }

        result.AddRange(arguments);
        if (!NativeBorder && FinderBorder is FzfBorderStyle.Undefined or FzfBorderStyle.Line)
        {
            result.Add("--border=rounded");
        }

        result.AddRange(["--no-popup", "--no-height"]);
        return result;
    }

    /// <summary>Gives the arguments of <c>tmux</c> or <c>zellij</c> that open the popup and wait for the script to end.</summary>
    /// <param name="workingDirectory">The directory the popup starts in.</param>
    /// <param name="scriptPath">The script <c>sh</c> runs in the popup.</param>
    /// <returns>The program and its arguments.</returns>
    public (string Program, IReadOnlyList<string> Arguments) Command(string workingDirectory, string scriptPath) =>
        Multiplexer == FzfMultiplexer.Tmux
            ? ("tmux", TmuxArguments(workingDirectory, scriptPath))
            : ("zellij", ZellijArguments(workingDirectory, scriptPath));

    /// <summary>
    /// Writes the script the popup runs with <c>sh</c>: it exports this process's environment again and starts the finder with
    /// its streams on the given files. An exported bash function, whose variable's name no shell takes, goes through <c>env</c>.
    /// </summary>
    /// <param name="environment">This process's environment.</param>
    /// <param name="command">The program and arguments that start the finder.</param>
    /// <param name="inputPath">What the finder reads as standard input, or <see langword="null"/> for the popup's terminal.</param>
    /// <param name="outputPath">Where its standard output goes.</param>
    /// <returns>The script.</returns>
    public static string Script(IReadOnlyDictionary<string, string> environment, IReadOnlyList<string> command, string? inputPath, string outputPath)
    {
        // tmux may give the popup these three even when they are unset here.
        StringBuilder script = new("FZF_DEFAULT_COMMAND=\nFZF_DEFAULT_OPTS=\nFZF_DEFAULT_OPTS_FILE=\n");
        script.AppendJoin(string.Empty, environment.Where(variable => IsExported(variable.Key)).Select(ExportLine));
        script.Append(FunctionWords(environment));
        script.AppendJoin(' ', command.Select(Quote)).Append(" --proxy-script \"$0\"");
        return script.Append(Redirections(inputPath, outputPath)).Append('\n').ToString();
    }

    /// <summary>Quotes a word for a POSIX shell, which then takes every character of it as it is.</summary>
    /// <param name="word">The word.</param>
    /// <returns>The quoted word.</returns>
    internal static string Quote(string word) => "'" + word.Replace("'", "'\\''", StringComparison.Ordinal) + "'";

    private static FzfPopupPlan For(FzfOptions options, FzfSizes sizes, FzfPopup popup, FzfMultiplexer multiplexer)
    {
        FzfBorderStyle border = FzfBorderStyles.From(options, FzfBorderStyles.UnixDefault).Border;

        // Zellij's own border is the handle that moves and resizes the pane, so fzf keeps it unless a border was asked for.
        bool isNative = popup.BorderNative || (multiplexer == FzfMultiplexer.Zellij && HasNoBox(border));
        string label = options.InteractiveOrder.LastOrDefault(option => option.Key == "border-label").Value ?? string.Empty;
        return new FzfPopupPlan(multiplexer, popup, isNative, border, sizes.Margin != FzfSides.None, FzfAnsiEscapes.Strip(label));
    }

    private static string ExportLine(KeyValuePair<string, string> variable) => "export " + variable.Key + "=" + Quote(variable.Value) + "\n";

    // env takes a variable of any name, so an exported function reaches bash as it left it.
    private static string FunctionWords(IReadOnlyDictionary<string, string> environment)
    {
        string words = string.Concat(environment.Where(variable => IsBashFunction(variable.Key)).Select(FunctionWord));
        return words.Length == 0 ? string.Empty : "env " + words;
    }

    private static string FunctionWord(KeyValuePair<string, string> variable) => Quote(variable.Key + "=" + variable.Value) + " ";

    private static string Redirections(string? inputPath, string outputPath) =>
        (inputPath is null ? string.Empty : " < " + Quote(inputPath)) + " > " + Quote(outputPath);

    // A --height that --no-height has not undone, and that no --tmux or --popup follows.
    private static bool IsHeightAfterPopup(FzfOptions options)
    {
        int height = options.InteractiveOrder.FindLastIndex(option => option.Key is "height" or "no-height");
        return height > options.InteractiveOrder.FindLastIndex(option => option.Key is "tmux" or "popup")
            && options.InteractiveOrder[height].Key == "height";
    }

    private static FzfMultiplexer? MultiplexerIn(Func<string, string?> readVariable)
    {
        if (!string.IsNullOrEmpty(readVariable("TMUX")))
        {
            return FzfMultiplexer.Tmux;
        }

        return string.IsNullOrEmpty(readVariable("ZELLIJ")) ? null : FzfMultiplexer.Zellij;
    }

    // No border that draws a box, which is all the pane's own border would repeat.
    private static bool HasNoBox(FzfBorderStyle border) => border is FzfBorderStyle.Undefined or FzfBorderStyle.Line or FzfBorderStyle.None;

    // A name a shell takes, and not one that only the finder outside is to see.
    private static bool IsExported(string name) =>
        name.Length > 0
        && !char.IsAsciiDigit(name[0])
        && name.All(character => char.IsAsciiLetterOrDigit(character) || character == '_')
        && !name.StartsWith("__FZF_INTERNAL_", StringComparison.Ordinal);

    private static bool IsBashFunction(string name) =>
        name.StartsWith("BASH_FUNC_", StringComparison.Ordinal) && name.EndsWith("%%", StringComparison.Ordinal);

    // tmux ends a command at an argument ending in ';', and expands '#' in the directory as a format.
    private static string EscapeTmuxFormat(string text)
    {
        string doubled = text.Replace("#", "##", StringComparison.Ordinal);
        return doubled.EndsWith(';') ? doubled[..^1] + "\\;" : doubled;
    }

    private static string SizeText(FzfSize size) => ((int)size.Value).ToString(CultureInfo.InvariantCulture) + (size.IsPercent ? "%" : string.Empty);

    private List<string> TmuxArguments(string workingDirectory, string scriptPath)
    {
        List<string> result = ["display-popup", "-E", "-d", EscapeTmuxFormat(workingDirectory)];
        if (!NativeBorder)
        {
            result.Add("-B");
        }

        result.AddRange(Popup.Position switch
        {
            FzfPopupPosition.Up => ["-xC", "-y0"],
            FzfPopupPosition.Down => ["-xC", "-y9999"],
            FzfPopupPosition.Left => ["-x0", "-yC"],
            FzfPopupPosition.Right => ["-xR", "-yC"],
            _ => (string[])["-xC", "-yC"],
        });
        result.AddRange(["-w" + SizeText(Popup.Width), "-h" + SizeText(Popup.Height), "sh", scriptPath]);
        return result;
    }

    private List<string> ZellijArguments(string workingDirectory, string scriptPath)
    {
        List<string> result = ["run", "--floating", "--close-on-exit", "--block-until-exit", "--cwd", workingDirectory];
        if (NativeBorder)
        {
            // One argument, so that a label starting with a hyphen is not read as an option. Empty unless fzf leaves the label
            // to the pane, so that Zellij does not name it after the command.
            result.Add("--name=" + (HasNoBox(FinderBorder) ? Label : string.Empty));
        }
        else
        {
            result.AddRange(["--borderless", "true"]);
        }

        result.AddRange(Popup.Position switch
        {
            FzfPopupPosition.Up => ["-y", "0"],
            FzfPopupPosition.Down => ["-y", "9999"],
            FzfPopupPosition.Left => ["-x", "0"],
            FzfPopupPosition.Right => ["-x", "9999"],
            _ => (string[])[],
        });
        result.AddRange(["--width", SizeText(Popup.Width), "--height", SizeText(Popup.Height), "--", "sh", scriptPath]);
        return result;
    }
}
