namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>Reads the letters that change settings, such as <c>(?i-s)</c>.</summary>
/// <param name="cursor">Where the pattern is read.</param>
internal sealed class Pcre2OptionReader(Pcre2Cursor cursor)
{
    // What can stand after "a", to name one of the classes it holds to ASCII.
    private static readonly Dictionary<char, Pcre2AsciiClasses> AsciiLetters = new()
    {
        ['D'] = Pcre2AsciiClasses.Digits,
        ['S'] = Pcre2AsciiClasses.Space,
        ['W'] = Pcre2AsciiClasses.Word,
        ['P'] = Pcre2AsciiClasses.Posix | Pcre2AsciiClasses.PosixDigits,
        ['T'] = Pcre2AsciiClasses.PosixDigits,
    };

    /// <summary>Reads the letters after <c>(?</c> and the closing parenthesis or colon.</summary>
    /// <param name="flags">The settings.</param>
    /// <param name="inGroup">The settings in the group that a colon starts; null when a parenthesis is next, and they hold for what follows.</param>
    /// <returns>The settings for what follows.</returns>
    public Pcre2Flags Read(Pcre2Flags flags, out Pcre2Flags? inGroup)
    {
        Pcre2Flags changed = flags;
        bool canTurnOff = !cursor.Take("^");
        if (!canTurnOff)
        {
            changed = flags.Reset();
        }

        changed = ReadLetters(changed, canTurnOff);
        inGroup = cursor.Current == ':' ? changed : null;
        cursor.Index++;
        return inGroup is null ? changed : flags;
    }

    private Pcre2Flags ReadLetters(Pcre2Flags flags, bool canTurnOff)
    {
        bool isOn = true;
        while (cursor.Current is not (':' or ')'))
        {
            cursor.Require(!cursor.IsAtEnd, Pcre2Reasons.MissingParenthesis);
            if (cursor.Current == '-')
            {
                cursor.Require(isOn && canTurnOff, "invalid hyphen in option setting");
                cursor.Index++;
                isOn = false;
                continue;
            }

            flags = ReadLetter(flags, isOn);
        }

        return flags;
    }

    private Pcre2Flags ReadLetter(Pcre2Flags flags, bool isOn)
    {
        if (cursor.Take("xx"))
        {
            return flags with { IsExtended = isOn, IsExtendedInClass = isOn };
        }

        if (cursor.Take("a"))
        {
            return ReadAscii(flags, isOn);
        }

        Pcre2Flags? changed = flags.With(cursor.Current, isOn);
        cursor.Require(changed is not null, Pcre2Reasons.UnknownOption);
        cursor.Index++;
        return changed.Value;
    }

    private Pcre2Flags ReadAscii(Pcre2Flags flags, bool isOn)
    {
        if (AsciiLetters.TryGetValue(cursor.Current, out Pcre2AsciiClasses named))
        {
            cursor.Index++;
        }
        else
        {
            named = Pcre2AsciiClasses.All;
        }

        return flags with { AsciiClasses = isOn ? flags.AsciiClasses | named : flags.AsciiClasses & ~named };
    }
}
