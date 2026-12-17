// Altered C# port of duff 0.5.2 src/duff.c main's option loop
// (Copyright (c) 2005 Camilla Berglund, zlib/libpng licence); not the original software.
using Snip.Duff.Grouping;
using Snip.Duff.Verification;

namespace Snip.Duff;

/// <summary>
/// Parses duff's options with glibc <c>getopt</c>'s rules for the string <c>0HLPad:ef:hl:pqrtvz</c>:
/// bundled letters, an argument attached or in the next word, operands anywhere (permuted to
/// the end) and <c>--</c> ending the options. Each option acts as it is met, as duff's
/// <c>switch</c> does: <c>-h</c>, <c>-v</c> and errors stop at once.
/// </summary>
internal sealed class DuffOptionParser(TextWriter output, TextWriter error)
{
    private const string TakesArgument = "dfl";

    private static readonly Dictionary<char, Action<DuffOptions>> Flags = new()
    {
        ['0'] = options => options.NullTerminate = true,
        ['H'] = options => options.SymlinkMode = DuffSymlinkMode.Arguments,
        ['L'] = options => options.SymlinkMode = DuffSymlinkMode.All,
        ['P'] = options => options.SymlinkMode = DuffSymlinkMode.None,
        ['a'] = options => options.AllFiles = true,
        ['e'] = options => options.Excess = true,
        ['p'] = options => options.Physical = true,
        ['q'] = options => options.Quiet = true,
        ['r'] = options => options.Recursive = true,
        ['t'] = options => options.Thorough = true,
        ['z'] = options => options.IgnoreEmpty = true,
    };

    private static readonly Dictionary<string, DuffDigestAlgorithm> Digests = new(StringComparer.OrdinalIgnoreCase)
    {
        ["sha1"] = DuffDigestAlgorithm.Sha1,
        ["sha256"] = DuffDigestAlgorithm.Sha256,
        ["sha384"] = DuffDigestAlgorithm.Sha384,
        ["sha512"] = DuffDigestAlgorithm.Sha512,
    };

    /// <summary>Parses <paramref name="arguments"/> into <paramref name="options"/>.</summary>
    /// <returns>The exit code when duff stops before searching (0 for <c>-h</c> and <c>-v</c>, 1 for an error), or <see langword="null"/> to search.</returns>
    public int? Parse(IReadOnlyList<string> arguments, DuffOptions options)
    {
        for (int index = 0; index < arguments.Count; index++)
        {
            string argument = arguments[index];
            if (argument == "--")
            {
                options.Operands.AddRange(arguments.Skip(index + 1));
                break;
            }

            int? exitCode = argument.Length > 1 && argument[0] == '-'
                ? ParseCluster(arguments, ref index, options)
                : AddOperand(argument, options);
            if (exitCode is not null)
            {
                return exitCode;
            }
        }

        return CheckHeaderFormat(options);
    }

    private static int? AddOperand(string argument, DuffOptions options)
    {
        options.Operands.Add(argument);
        return null;
    }

    private int? ParseCluster(IReadOnlyList<string> arguments, ref int index, DuffOptions options)
    {
        string cluster = arguments[index];
        for (int position = 1; position < cluster.Length; position++)
        {
            char letter = cluster[position];
            if (TakesArgument.Contains(letter, StringComparison.Ordinal))
            {
                string? value = position + 1 < cluster.Length ? cluster[(position + 1)..] : NextArgument(arguments, ref index);
                return value is null ? Refuse($"option requires an argument -- '{letter}'") : ApplyArgument(letter, value, options);
            }

            int? exitCode = ApplyLetter(letter, options);
            if (exitCode is not null)
            {
                return exitCode;
            }
        }

        return null;
    }

    private static string? NextArgument(IReadOnlyList<string> arguments, ref int index)
    {
        if (index + 1 >= arguments.Count)
        {
            return null;
        }

        index++;
        return arguments[index];
    }

    private int? ApplyLetter(char letter, DuffOptions options)
    {
        if (Flags.TryGetValue(letter, out Action<DuffOptions>? apply))
        {
            apply(options);
            return null;
        }

        return letter switch
        {
            'h' => Print(DuffMessages.Usage),
            'v' => Print(DuffMessages.Version),
            _ => Refuse($"invalid option -- '{letter}'"),
        };
    }

    private int? ApplyArgument(char letter, string value, DuffOptions options)
    {
        switch (letter)
        {
            case 'd':
                return SetDigest(value, options);
            case 'f':
                options.HeaderFormat = value;
                return null;
            default:
                SetSampleLimit(value, options);
                return null;
        }
    }

    private int? SetDigest(string value, DuffOptions options)
    {
        if (!Digests.TryGetValue(value, out DuffDigestAlgorithm algorithm))
        {
            DuffMessages.Warn(error, $"{value} is not a supported digest function");
            return 1;
        }

        options.DigestAlgorithm = algorithm;
        return null;
    }

    // duff warns through warning(), which -q does not silence, and keeps the old limit.
    private void SetSampleLimit(string value, DuffOptions options)
    {
        if (DuffSampleLimit.TryParse(value, out long limit))
        {
            options.SampleLimit = limit;
            return;
        }

        DuffMessages.Warn(error, $"Ignoring invalid sample limit {value}");
    }

    private int? CheckHeaderFormat(DuffOptions options)
    {
        options.HeaderFormat ??= ClusterHeader.DefaultFormat(options.Thorough);
        if (options.Thorough && ClusterHeader.UsesDigest(options.HeaderFormat))
        {
            DuffMessages.Warn(error, "Digest (%d) is not calculated in thorough mode (-t)");
            return 1;
        }

        return null;
    }

    private int? Print(string text)
    {
        output.Write(text);
        return 0;
    }

    // glibc getopt writes its own diagnostic; duff's default case then prints usage and exits 1.
    private int? Refuse(string diagnostic)
    {
        DuffMessages.Warn(error, diagnostic);
        output.Write(DuffMessages.Usage);
        return 1;
    }
}
