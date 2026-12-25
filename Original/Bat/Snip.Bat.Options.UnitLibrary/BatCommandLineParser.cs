namespace Snip.Bat.Options;

/// <summary>Parses bat's arguments the way clap 4 does for bat 0.27.0: long and short names, bundled short flags, attached and separate values, overrides, repeats and conflicts.</summary>
internal sealed class BatCommandLineParser
{
    private readonly BatCommandDefinition definition;
    private readonly IReadOnlyList<string> tokens;
    private readonly BatCommandLineErrors errors;
    private readonly BatArgumentMatches matches = new();
    private BatArgumentOccurrence? pending;
    private BatArgumentSpec? missingValue;
    private int index;
    private int argumentsGiven;
    private bool emptyFileGiven;

    private BatCommandLineParser(BatCommandDefinition definition, IReadOnlyList<string> tokens, string programName)
    {
        this.definition = definition;
        this.tokens = tokens;
        errors = new BatCommandLineErrors(programName, definition);
    }

    /// <summary>Parses the arguments of one command.</summary>
    /// <param name="definition">The command.</param>
    /// <param name="tokens">The arguments, without the program name or the subcommand name.</param>
    /// <param name="programName">The executable's name for usage lines.</param>
    /// <returns>The arguments and files found.</returns>
    /// <exception cref="BatCommandLineException">The arguments break one of clap's rules.</exception>
    public static BatArgumentMatches Parse(BatCommandDefinition definition, IReadOnlyList<string> tokens, string programName)
    {
        BatCommandLineParser parser = new(definition, tokens, programName);
        parser.ParseTokens();
        if (!parser.matches.ParseEnded)
        {
            parser.ResolvePending();
            parser.CheckConflicts();
            parser.CheckRequired();
        }

        return parser.matches;
    }

    private void ParseTokens()
    {
        for (index = 0; index < tokens.Count && !matches.ParseEnded; index++)
        {
            string token = tokens[index];
            if (token == "--")
            {
                ResolvePendingOption();
                AddFiles(tokens.Skip(index + 1));
                return;
            }

            ParseToken(token);
        }
    }

    private void ParseToken(string token)
    {
        if (token.StartsWith("--", StringComparison.Ordinal))
        {
            ParseLong(token[2..]);
        }
        else if (token.Length > 1 && token[0] == '-')
        {
            ParseShortBundle(token);
        }
        else
        {
            ResolvePendingOption();
            AddFiles([token]);
        }
    }

    // clap shows the arguments given on the usage line of an unknown long option only.
    private void AddFiles(IEnumerable<string> files)
    {
        foreach (string file in files)
        {
            if (!definition.TakesFiles)
            {
                throw errors.UnknownArgument(file, null, [], false);
            }

            emptyFileGiven |= file.Length == 0;
            matches.Files.Add(file);
        }
    }

    private void ParseLong(string body)
    {
        int equals = body.IndexOf('=');
        string name = equals < 0 ? body : body[..equals];
        string? attached = equals < 0 ? null : body[(equals + 1)..];
        BatArgumentSpec spec = definition.FindLong(name)
            ?? throw errors.UnknownArgument("--" + name, BatSimilarArgument.Suggest(definition, name), VisibleUsed(), matches.Files.Count > 0);
        RejectFlagValue(spec, attached);
        ResolvePending();
        BatArgumentOccurrence occurrence = Start(spec, false);
        if (spec.TakesValue)
        {
            TakeValue(occurrence, attached);
        }
    }

    private void RejectFlagValue(BatArgumentSpec spec, string? attached)
    {
        if (!spec.TakesValue && attached is not null)
        {
            throw errors.UnexpectedValue(spec, attached, [.. VisibleUsed().Where(used => used != pending?.Spec)]);
        }
    }

    private void ParseShortBundle(string token)
    {
        for (int position = 1; position < token.Length && !matches.ParseEnded; position++)
        {
            BatArgumentSpec spec = definition.FindShort(token[position])
                ?? throw errors.UnknownArgument("-" + token[position], null, [], false);
            ResolvePending();
            BatArgumentOccurrence occurrence = Start(spec, true);
            if (spec.TakesValue)
            {
                string rest = token[(position + 1)..];
                TakeValue(occurrence, rest.Length == 0 ? null : StripOneEquals(rest));
                return;
            }
        }
    }

    private void TakeValue(BatArgumentOccurrence occurrence, string? attached)
    {
        if (attached is not null)
        {
            AddValue(occurrence, attached);
            return;
        }

        bool hasNext = index + 1 < tokens.Count;
        if (hasNext && (occurrence.Spec.AllowHyphenValues || !LooksLikeArgument(tokens[index + 1])))
        {
            index++;
            occurrence.Values.Add(tokens[index]);
            pending = occurrence;
            return;
        }

        missingValue = occurrence.Spec;
    }

    private static string StripOneEquals(string rest) => rest[0] == '=' ? rest[1..] : rest;

    private static bool LooksLikeArgument(string token) => token.Length > 1 && token[0] == '-';

    // clap checks the FILE arguments once an option follows them, and an option's own value once any argument does.
    private void ResolvePending()
    {
        if (emptyFileGiven)
        {
            throw errors.FileRequired();
        }

        ResolvePendingOption();
    }

    private void ResolvePendingOption()
    {
        if (missingValue is not null)
        {
            throw errors.ValueRequired(missingValue);
        }

        if (pending is not null)
        {
            BatArgumentOccurrence resolved = pending;
            pending = null;
            CheckValue(resolved.Spec, resolved.Values[^1]);
        }
    }

    private void AddValue(BatArgumentOccurrence occurrence, string value)
    {
        CheckValue(occurrence.Spec, value);
        occurrence.Values.Add(value);
    }

    private void CheckValue(BatArgumentSpec spec, string value)
    {
        if (value.Length == 0 && spec.RefusesEmptyValue)
        {
            throw errors.ValueRequired(spec);
        }

        if (!spec.IsPossible(value))
        {
            throw errors.InvalidValue(spec, value, null);
        }

        string? reason = spec.Validate?.Invoke(value);
        if (reason is not null)
        {
            throw errors.InvalidValue(spec, value, reason);
        }
    }

    private BatArgumentOccurrence Start(BatArgumentSpec spec, bool givenShort)
    {
        BatArgumentOccurrence? occurrence = matches.Find(spec);
        if (occurrence is not null && !spec.Repeatable)
        {
            throw errors.MultipleTimes(spec);
        }

        matches.Arguments.RemoveAll(other => other.Spec != spec && spec.OverridesArgument(other.Spec));
        if (occurrence is null)
        {
            occurrence = new BatArgumentOccurrence(spec);
            matches.Arguments.Add(occurrence);
        }
        else if (spec.Kind == BatArgumentKind.Value)
        {
            occurrence.Values.Clear();
        }

        occurrence.Count++;
        occurrence.LastPosition = ++argumentsGiven;
        occurrence.LastGivenShort = givenShort;
        matches.ParseEnded = spec.EndsParse;
        return occurrence;
    }

    private List<BatArgumentSpec> VisibleUsed() => [.. matches.Arguments.Select(occurrence => occurrence.Spec).Where(spec => !spec.Hidden && spec != missingValue)];

    private void CheckConflicts()
    {
        List<BatArgumentSpec> given = [.. matches.Arguments.Select(occurrence => occurrence.Spec)];
        foreach (BatArgumentSpec spec in given)
        {
            List<BatArgumentSpec> conflicts = [.. given.Where(spec.ConflictsWithArgument)];
            if (conflicts.Count > 0)
            {
                throw errors.Conflict(spec, conflicts, VisibleUsed(), matches.Files.Count > 0);
            }
        }
    }

    private void CheckRequired()
    {
        List<BatArgumentSpec> given = [.. matches.Arguments.Select(occurrence => occurrence.Spec)];
        List<BatArgumentSpec> missing = [.. definition.Arguments.Where(required =>
            given.Exists(spec => spec.Requires == required.Long) && !given.Contains(required) && !given.Exists(required.ConflictsWithArgument))];
        if (missing.Count > 0)
        {
            throw errors.MissingRequired(missing, VisibleUsed());
        }
    }
}
