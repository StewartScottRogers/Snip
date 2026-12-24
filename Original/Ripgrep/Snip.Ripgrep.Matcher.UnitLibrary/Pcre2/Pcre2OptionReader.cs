namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>Reads the letters that change settings, such as <c>(?i-s)</c>.</summary>
/// <param name="cursor">Where the pattern is read.</param>
/// <param name="checks">What is checked once all is read.</param>
internal sealed class Pcre2OptionReader(Pcre2Cursor cursor, Pcre2Checks checks)
{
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

        char letter = cursor.Current;
        if (flags.With(letter, isOn) is Pcre2Flags changed)
        {
            cursor.Index++;
            return changed;
        }

        ReadUnsupported(letter, isOn);
        return flags;
    }

    private void ReadUnsupported(char letter, bool isOn)
    {
        cursor.Require("arJ".Contains(letter), Pcre2Reasons.UnknownOption);
        int start = cursor.Index++;
        if (letter == 'J' && isOn)
        {
            // Reading on would mean telling groups of one name apart.
            cursor.RefuseUnsupported(start, "the option J");
        }

        if (letter == 'a' && "DPSTW".Contains(cursor.Current))
        {
            cursor.Index++;
        }

        // They are off to start with, so turning them off changes nothing.
        if (isOn)
        {
            checks.AddUnsupported(start, $"the option {letter}");
        }
    }
}
