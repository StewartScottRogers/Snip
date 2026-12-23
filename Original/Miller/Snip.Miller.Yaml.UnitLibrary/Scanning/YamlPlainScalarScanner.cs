// Ported to C# from scannerc.go of go.yaml.in/yaml/v3 v3.0.6 (MIT, Kirill Simonov and Canonical Ltd), and changed. See Licences/.
using Snip.Miller.Yaml.Nodes;

namespace Snip.Miller.Yaml.Scanning;

/// <summary>Reads a scalar without quotes, which may go on over more lines.</summary>
internal static class YamlPlainScalarScanner
{
    /// <summary>Reads the scalar that starts here.</summary>
    /// <param name="input">The text, at the scalar's first character.</param>
    /// <param name="indent">The smallest column a later line of the scalar may start in.</param>
    /// <param name="inFlow">Whether the scalar is inside brackets or braces.</param>
    /// <param name="endedAfterBreak">Whether line breaks after the scalar were taken with it.</param>
    /// <returns>The scalar.</returns>
    public static YamlToken Scan(YamlCharacterInput input, long indent, bool inFlow, out bool endedAfterBreak)
    {
        YamlMark start = input.Mark;
        YamlTextBuilder text = new();
        YamlFoldedSpace space = new(input);
        input.Require(4);
        while (!input.IsAtDocumentMarker() && input[0] != '#')
        {
            if (!IsAtScalarEnd(input, inFlow))
            {
                space.FoldInto(text);
                ReadWord(input, inFlow, text);
            }

            if (!TryTakeSpace(input, space, indent, start) || !IsIndented(input, indent, inFlow))
            {
                break;
            }

            input.Require(4);
        }

        endedAfterBreak = space.HasBreak;
        return new YamlToken(YamlTokenKind.Scalar, start) { Value = text.ToString(), Style = YamlScalarStyle.Plain };
    }

    private static bool IsIndented(YamlCharacterInput input, long indent, bool inFlow) => inFlow || input.Mark.Column >= indent;

    private static bool TryTakeSpace(YamlCharacterInput input, YamlFoldedSpace space, long indent, YamlMark start)
    {
        if (!input.IsBlank(0) && !input.IsBreak(0))
        {
            return false;
        }

        space.Take(indent, start);
        return true;
    }

    private static void ReadWord(YamlCharacterInput input, bool inFlow, YamlTextBuilder text)
    {
        while (!IsAtScalarEnd(input, inFlow))
        {
            input.ReadInto(text);
            input.Require(2);
        }
    }

    private static bool IsAtScalarEnd(YamlCharacterInput input, bool inFlow) =>
        input.IsBlankBreakOrEnd(0)
        || (input[0] == ':' && input.IsBlankBreakOrEnd(1))
        || (inFlow && ",?[]{}"u8.Contains(input[0]));
}
