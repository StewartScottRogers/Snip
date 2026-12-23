// Ported to C# from scannerc.go of go.yaml.in/yaml/v3 v3.0.6 (MIT, Kirill Simonov and Canonical Ltd), and changed. See Licences/.
namespace Snip.Miller.Yaml.Scanning;

/// <summary>Steps over comments. The nodes do not keep them.</summary>
internal static class YamlCommentScanner
{
    // The library looks this far ahead for the next comment.
    private const int LookAhead = 512;

    /// <summary>Steps over a comment that follows a token on its line.</summary>
    public static void SkipLineComment(YamlCharacterInput input)
    {
        if (input.BreaksSinceText > 0)
        {
            return;
        }

        int peek = 0;
        input.Require(1);
        while (peek < LookAhead - 1 && input.IsBlank(peek))
        {
            peek++;
            input.Require(peek + 1);
        }

        if (input[peek] == '#')
        {
            SkipComment(input, peek);
        }
    }

    /// <summary>
    /// Steps over a comment and the comments on the lines below it. Tabs may indent those, though not the first one.
    /// </summary>
    public static void SkipCommentLines(YamlCharacterInput input)
    {
        int peek = 0;
        while (peek < LookAhead)
        {
            input.Require(peek + 1);
            if (input[peek] == '#')
            {
                SkipComment(input, peek);
                peek = 0;
            }
            else if (!input.IsBlank(peek) && !input.IsBreak(peek))
            {
                return;
            }

            // After a comment this steps over the first byte of its line break, as the library does.
            peek++;
        }
    }

    private static void SkipComment(YamlCharacterInput input, int offset)
    {
        long comment = input.Mark.Index + offset;
        input.Require(1);
        while (input.Mark.Index < comment)
        {
            if (input.IsBreak(0))
            {
                input.SkipBreak();
            }
            else
            {
                input.Skip();
            }

            input.Require(1);
        }

        input.SkipToBreakOrEnd();
    }
}
