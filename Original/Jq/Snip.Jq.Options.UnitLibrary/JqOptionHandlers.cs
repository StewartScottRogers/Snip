using System.Globalization;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Options;

/// <summary>The options of jq-1.8.2's <c>main</c> that take parameters or change how operands are read, translated from <c>src/main.c</c>.</summary>
internal static class JqOptionHandlers
{
    private const string LibraryPathUsage = "-L takes a parameter: (e.g. -L /search/path or -L/search/path)";

    /// <summary><c>-L dir</c>, <c>-Ldir</c>, <c>--library-path dir</c>.</summary>
    public static JqParseResult? LibraryPath(JqParseState state)
    {
        if (state.ShortRemainder is not null)
        {
            state.AddLibraryPath(state.ShortRemainder);
            state.ShortRemainder = null;
            return null;
        }

        if (state.ArgumentsAfterCurrent < 1)
        {
            return JqParseResult.UsageError(state.Build(), LibraryPathUsage);
        }

        state.AddLibraryPath(state.TakeNext());
        return null;
    }

    /// <summary><c>--indent n</c>: <c>strtol</c> base 10 over the whole parameter, -1 (a tab) to 7.</summary>
    public static JqParseResult? Indent(JqParseState state)
    {
        if (state.ArgumentsAfterCurrent < 1)
        {
            return JqParseResult.UsageError(state.Build(), "jq: --indent takes one parameter");
        }

        bool isNumber = long.TryParse(state.TakeNext(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long indent);
        if (!isNumber || indent < -1 || indent > 7)
        {
            return JqParseResult.UsageError(state.Build(), "jq: --indent takes a number between -1 and 7");
        }

        bool tab = indent == -1;
        state.Flags = state.Flags with { Pretty = true, UseTab = tab, IndentWidth = tab ? 0 : (int)indent };
        return null;
    }

    /// <summary><c>--args</c> and <c>--jsonargs</c>: what the operands after the program become.</summary>
    public static JqParseResult? PositionalMode(JqParseState state, bool json)
    {
        state.FurtherArgumentsAreStrings = !json;
        state.FurtherArgumentsAreJson = json;
        return null;
    }

    /// <summary><c>--arg name value</c>: the first value given for a name wins.</summary>
    public static JqParseResult? Arg(JqParseState state)
    {
        if (state.ArgumentsAfterCurrent < 2)
        {
            return JqParseResult.UsageError(state.Build(), "jq: --arg takes two parameters (e.g. --arg varname value)");
        }

        string name = state.TakeNext();
        string value = state.TakeNext();
        AddNamedOnce(state, name, new JqString(value));
        return null;
    }

    /// <summary><c>--argjson name text</c>: the text is parsed only when the name is new.</summary>
    public static JqParseResult? ArgJson(JqParseState state)
    {
        if (state.ArgumentsAfterCurrent < 2)
        {
            return JqParseResult.UsageError(state.Build(), "jq: --argjson takes two parameters (e.g. --argjson varname text)");
        }

        string name = state.TakeNext();
        string text = state.TakeNext();
        if (state.HasNamed(name))
        {
            return null;
        }

        JqValue? value = JqArgumentValues.ParseSingleValue(text);
        if (value is null)
        {
            return JqParseResult.UsageError(state.Build(), "jq: invalid JSON text passed to --argjson");
        }

        state.AddNamed(name, value);
        return null;
    }

    /// <summary><c>--rawfile name file</c> and <c>--slurpfile name file</c>: the file is read only when the name is new.</summary>
    public static JqParseResult? ArgumentFile(JqParseState state, bool raw)
    {
        string which = raw ? "rawfile" : "slurpfile";
        if (state.ArgumentsAfterCurrent < 2)
        {
            return JqParseResult.UsageError(state.Build(), $"jq: --{which} takes two parameters (e.g. --{which} varname filename)");
        }

        string name = state.TakeNext();
        string path = state.TakeNext();
        if (state.HasNamed(name))
        {
            return null;
        }

        string? error = LoadArgumentFile(state, name, path, raw);
        return error is null ? null : JqParseResult.FileError(state.Build(), $"jq: Bad JSON in --{which} {name} {path}: {error}");
    }

    /// <summary><c>--run-tests</c>: the arguments after it go to the test runner, and the loop ends.</summary>
    public static JqParseResult? RunTests(JqParseState state)
    {
        List<string> rest = [.. state.Arguments.Skip(state.Index + 1)];
        return JqParseResult.RunTests(state.Build(), rest);
    }

    private static void AddNamedOnce(JqParseState state, string name, JqValue value)
    {
        if (!state.HasNamed(name))
        {
            state.AddNamed(name, value);
        }
    }

    /// <summary><c>jv_load_file</c>: adds the file's value under <paramref name="name"/>, or returns why it could not.</summary>
    private static string? LoadArgumentFile(JqParseState state, string name, string path, bool raw)
    {
        JqArgumentFileContent content = state.Files.Read(path);
        if (content.Bytes is null)
        {
            return $"Could not open {path}: {content.OpenFailure}";
        }

        string? error = null;
        JqValue? value = raw ? JqArgumentValues.RawText(content.Bytes) : JqArgumentValues.SlurpValues(content.Bytes, out error);
        if (value is not null)
        {
            state.AddNamed(name, value);
        }

        return error;
    }
}
