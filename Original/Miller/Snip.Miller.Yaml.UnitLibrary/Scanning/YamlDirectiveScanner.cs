// Ported to C# from scannerc.go of go.yaml.in/yaml/v3 v3.0.6 (MIT, Kirill Simonov and Canonical Ltd), and changed. See Licences/.
namespace Snip.Miller.Yaml.Scanning;

/// <summary>Reads a line that starts with <c>%</c>: <c>%YAML 1.1</c> or <c>%TAG handle prefix</c>.</summary>
internal static class YamlDirectiveScanner
{
    private const int LongestVersionPart = 2;

    /// <summary>Reads the directive whose <c>%</c> is here, with its line break.</summary>
    public static YamlToken Scan(YamlCharacterInput input)
    {
        YamlMark start = input.Mark;
        input.Skip();
        YamlToken directive = ReadName(input, start) switch
        {
            "YAML" => ReadVersion(input, start),
            "TAG" => ReadTagPrefix(input, start),
            _ => throw YamlException.FromScanner(start, input.Mark, "found unknown directive name"),
        };
        input.SkipBlanks();
        if (input[0] == '#')
        {
            input.SkipToBreakOrEnd();
        }

        if (!input.IsBreakOrEnd(0))
        {
            throw YamlException.FromScanner(start, input.Mark, "did not find expected comment or line break");
        }

        input.SkipBreak();
        return directive;
    }

    private static string ReadName(YamlCharacterInput input, YamlMark start)
    {
        YamlTextBuilder name = new();
        YamlTagScanner.ReadWord(input, name);
        if (name.Length == 0)
        {
            throw YamlException.FromScanner(start, input.Mark, "could not find expected directive name");
        }

        return input.IsBlankBreakOrEnd(0)
            ? name.ToString()
            : throw YamlException.FromScanner(start, input.Mark, "found unexpected non-alphabetical character");
    }

    private static YamlToken ReadVersion(YamlCharacterInput input, YamlMark start)
    {
        input.SkipBlanks();
        int major = ReadVersionPart(input, start);
        if (input[0] != '.')
        {
            throw YamlException.FromScanner(start, input.Mark, "did not find expected digit or '.' character");
        }

        input.Skip();
        int minor = ReadVersionPart(input, start);
        return new YamlToken(YamlTokenKind.VersionDirective, start) { IsVersionOneOne = major == 1 && minor == 1 };
    }

    private static int ReadVersionPart(YamlCharacterInput input, YamlMark start)
    {
        input.Require(1);
        int value = 0;
        int length = 0;
        while (char.IsAsciiDigit((char)input[0]))
        {
            length++;
            if (length > LongestVersionPart)
            {
                throw YamlException.FromScanner(start, input.Mark, "found extremely long version number");
            }

            value = (value * 10) + input[0] - '0';
            input.Skip();
            input.Require(1);
        }

        return length > 0 ? value : throw YamlException.FromScanner(start, input.Mark, "did not find expected version number");
    }

    private static YamlToken ReadTagPrefix(YamlCharacterInput input, YamlMark start)
    {
        input.SkipBlanks();
        string handle = YamlTagScanner.ReadHandle(input, start);
        if (handle.Length > 1 && !handle.EndsWith('!'))
        {
            throw YamlException.FromScanner(start, input.Mark, "did not find expected '!'");
        }

        input.Require(1);
        if (!input.IsBlank(0))
        {
            throw YamlException.FromScanner(start, input.Mark, "did not find expected whitespace");
        }

        input.SkipBlanks();
        string prefix = YamlTagScanner.ReadUri(input, mayBeEmpty: false, start);
        return input.IsBlankBreakOrEnd(0)
            ? new YamlToken(YamlTokenKind.TagDirective, start) { Value = handle, Suffix = prefix }
            : throw YamlException.FromScanner(start, input.Mark, "did not find expected whitespace or line break");
    }
}
