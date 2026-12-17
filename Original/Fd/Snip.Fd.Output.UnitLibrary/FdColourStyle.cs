using System.Globalization;

namespace Snip.Fd.Output;

/// <summary>
/// Turns one <c>LS_COLORS</c> style (such as <c>01;34</c>) into the SGR parameters fd 10.5.2
/// prints for it (<c>1;34</c>): attributes first in ascending order, then the background, then
/// the foreground, as measured on 2026-12-16 (ADR-0019).
/// </summary>
public static class FdColourStyle
{
    /// <summary>
    /// Parses a style. Returns <see langword="null"/> when the style prints plain: it sets nothing,
    /// resets everything it set, or holds a code that is not a number from 0 to 255 or an
    /// incomplete 38/48 colour.
    /// </summary>
    /// <param name="codes">The style's codes, separated by ';'.</param>
    /// <returns>The SGR parameters fd prints between <c>ESC[</c> and <c>m</c>, or <see langword="null"/>.</returns>
    public static string? Parse(string codes)
    {
        ArgumentNullException.ThrowIfNull(codes);
        byte[]? numbers = ParseNumbers(codes);
        if (numbers is null)
        {
            return null;
        }

        StyleState state = new();
        int index = 0;
        while (index < numbers.Length)
        {
            index = state.Apply(numbers, index);
            if (index < 0)
            {
                return null;
            }
        }

        return state.Render();
    }

    private static byte[]? ParseNumbers(string codes)
    {
        string[] parts = codes.Split(';');
        byte[] numbers = new byte[parts.Length];
        for (int index = 0; index < parts.Length; index++)
        {
            if (!byte.TryParse(parts[index], NumberStyles.None, CultureInfo.InvariantCulture, out numbers[index]))
            {
                return null;
            }
        }

        return numbers;
    }

    private sealed class StyleState
    {
        private readonly SortedSet<int> attributes = [];
        private string? foreground;
        private string? background;

        /// <summary>Applies the code at <paramref name="index"/>; returns the next index, or -1 when the style is invalid.</summary>
        public int Apply(byte[] numbers, int index)
        {
            int code = numbers[index];
            if (code is 38 or 48)
            {
                return ApplyExtendedColour(numbers, index);
            }

            if (code <= 9)
            {
                ApplyAttribute(code);
            }
            else if (!ApplyForeground(code))
            {
                ApplyBackground(code);
            }

            return index + 1;
        }

        public string? Render()
        {
            List<string> parameters = [.. attributes.Select(attribute => attribute.ToString(CultureInfo.InvariantCulture))];
            AddIfSet(parameters, background);
            AddIfSet(parameters, foreground);
            return parameters.Count == 0 ? null : string.Join(';', parameters);
        }

        private static void AddIfSet(List<string> parameters, string? colour)
        {
            if (colour is not null)
            {
                parameters.Add(colour);
            }
        }

        private void ApplyAttribute(int code)
        {
            if (code == 0)
            {
                attributes.Clear();
                foreground = null;
                background = null;
                return;
            }

            attributes.Add(code == 6 ? 5 : code);
        }

        private bool ApplyForeground(int code)
        {
            if (code is >= 30 and <= 37)
            {
                foreground = code.ToString(CultureInfo.InvariantCulture);
            }
            else if (code is >= 90 and <= 97)
            {
                foreground = "38;5;" + (code - 82).ToString(CultureInfo.InvariantCulture);
            }
            else if (code == 39)
            {
                foreground = null;
            }
            else
            {
                return false;
            }

            return true;
        }

        private void ApplyBackground(int code)
        {
            if (code is >= 40 and <= 47)
            {
                background = code.ToString(CultureInfo.InvariantCulture);
            }
            else if (code is >= 100 and <= 107)
            {
                background = "48;5;" + (code - 92).ToString(CultureInfo.InvariantCulture);
            }
            else if (code == 49)
            {
                background = null;
            }
        }

        private int ApplyExtendedColour(byte[] numbers, int index)
        {
            int length = ExtendedColourLength(numbers, index);
            if (length == 0)
            {
                return -1;
            }

            string colour = string.Join(';', numbers.Skip(index).Take(length));
            if (numbers[index] == 38)
            {
                foreground = colour;
            }
            else
            {
                background = colour;
            }

            return index + length;
        }

        private static int ExtendedColourLength(byte[] numbers, int index)
        {
            int length = index + 1 < numbers.Length
                ? numbers[index + 1] switch
                {
                    5 => 3,
                    2 => 5,
                    _ => 0,
                }
                : 0;
            return index + length <= numbers.Length ? length : 0;
        }
    }
}
