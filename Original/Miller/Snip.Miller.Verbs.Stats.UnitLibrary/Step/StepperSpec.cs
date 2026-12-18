using System.Globalization;

namespace Snip.Miller.Verbs.Stats.Step;

/// <summary>
/// One stepper named on <c>-a</c>, read as mlr 6.24.0's step reads it: <c>counter</c>,
/// <c>delta[_n]</c>, <c>ewma</c>, <c>from-first</c>, <c>ratio[_n]</c>, <c>rprod</c>, <c>rsum</c>,
/// <c>shift[_n]</c>, <c>shift_lag[_n]</c>, <c>shift_lead[_n]</c> and <c>slwin_m_n</c>.
/// </summary>
/// <param name="Name">The name as given, which also names its output field.</param>
/// <param name="Kind">The stepper's base name, e.g. <c>shift_lag</c>, or <c>slwin</c>.</param>
/// <param name="Count">The count of a counted stepper, 1 by default.</param>
/// <param name="NumberBackward">How many records back the window keeps for it.</param>
/// <param name="NumberForward">How many records forward the window keeps for it.</param>
internal sealed record StepperSpec(string Name, string Kind, long Count, int NumberBackward, int NumberForward)
{
    private const string SlidingWindowPrefix = "slwin_";
    private static readonly string[] FixedNames = ["counter", "ewma", "from-first", "rprod", "rsum"];
    private static readonly string[] CountedNames = ["shift_lead", "shift_lag", "shift", "delta", "ratio"];

    /// <summary>Reads a stepper name.</summary>
    /// <param name="name">The name.</param>
    /// <param name="errorMessage">mlr's message, after <c>mlr step: </c>, when the name is not a stepper.</param>
    /// <returns>The stepper, or <see langword="null"/> with <paramref name="errorMessage"/> set.</returns>
    public static StepperSpec? Parse(string name, out string errorMessage)
    {
        StepperSpec? spec = FromName(name);
        errorMessage = spec is not null ? string.Empty : ErrorFor(name);
        return spec;
    }

    private static StepperSpec? FromName(string name)
    {
        if (FixedNames.Contains(name))
        {
            return new StepperSpec(name, name, 1, 0, 0);
        }

        return FromCountedName(name) ?? FromSlidingWindowName(name);
    }

    // A shift_lead count sizes the record window, so it must fit an array.
    private static StepperSpec? FromCountedName(string name)
    {
        if (!TryParseCounted(name, out string kind, out long count))
        {
            return null;
        }

        if (kind != "shift_lead")
        {
            return new StepperSpec(name, kind, count, 0, 0);
        }

        return count <= int.MaxValue ? new StepperSpec(name, kind, count, 0, (int)count) : null;
    }

    private static StepperSpec? FromSlidingWindowName(string name)
    {
        bool parsed = TryParseSlidingWindow(name, out long backward, out long forward);
        return parsed && IsWindowExtent(backward) && IsWindowExtent(forward)
            ? new StepperSpec(name, "slwin", 1, (int)backward, (int)forward)
            : null;
    }

    private static string ErrorFor(string name)
    {
        if (CountedNames.Any(baseName => name.StartsWith(baseName + "_", StringComparison.Ordinal)))
        {
            return $"stepper \"{name}\": count must be a positive integer";
        }

        return TryParseSlidingWindow(name, out _, out _)
            ? $"stepper needed non-negative num-backward & num-forward in {name}."
            : $"stepper \"{name}\" not found";
    }

    private static bool IsWindowExtent(long extent) => extent is >= 0 and <= int.MaxValue;

    private static bool TryParseCounted(string name, out string kind, out long count)
    {
        foreach (string baseName in CountedNames)
        {
            if (TryParseCount(name, baseName, out count))
            {
                kind = baseName;
                return true;
            }
        }

        kind = string.Empty;
        count = 0;
        return false;
    }

    private static bool TryParseCount(string name, string baseName, out long count)
    {
        count = 1;
        if (name == baseName)
        {
            return true;
        }

        string prefix = baseName + "_";
        string suffix = name.StartsWith(prefix, StringComparison.Ordinal) ? name[prefix.Length..] : string.Empty;
        return suffix.Length > 0
            && !suffix.ContainsAnyExceptInRange('0', '9')
            && long.TryParse(suffix, NumberStyles.None, CultureInfo.InvariantCulture, out count)
            && count >= 1;
    }

    // Go's fmt.Sscanf(name, "slwin_%d_%d", ...): each number with an optional sign, anything after the second ignored.
    private static bool TryParseSlidingWindow(string name, out long backward, out long forward)
    {
        int position = SlidingWindowPrefix.Length;
        backward = 0;
        forward = 0;
        return name.StartsWith(SlidingWindowPrefix, StringComparison.Ordinal)
            && TryReadInteger(name, ref position, out backward)
            && position < name.Length
            && name[position++] == '_'
            && TryReadInteger(name, ref position, out forward);
    }

    private static bool TryReadInteger(string text, ref int position, out long value)
    {
        int start = position;
        int digitsStart = position + (text.AsSpan(position).IndexOfAny('+', '-') == 0 ? 1 : 0);
        int digitsLength = text.AsSpan(digitsStart).IndexOfAnyExceptInRange('0', '9');
        position = digitsLength < 0 ? text.Length : digitsStart + digitsLength;

        value = 0;
        return position > digitsStart
            && long.TryParse(text.AsSpan(start, position - start), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);
    }
}
