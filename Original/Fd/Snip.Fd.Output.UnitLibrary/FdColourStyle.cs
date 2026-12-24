using System.Globalization;

namespace Snip.Fd.Output;

/// <summary>
/// Turns one <c>LS_COLORS</c> style (such as <c>01;34</c>) into the SGR parameters fd 10.5.2
/// prints for it (<c>1;34</c>): attributes first in ascending order, then the background, then
/// the foreground, as measured (ADR-0020, ADR-0324).
/// </summary>
public static class FdColourStyle
{
    private const int Foreground = 38;
    private const int Background = 48;
    private const int Underline = 58;

    private static readonly string[] NoStyle = [string.Empty, "0", "00"];
    private static readonly int[] ExtendedColours = [Foreground, Background, Underline];

    /// <summary>
    /// Parses a style. A 38, 48 or 58 colour that is incomplete ends it, and what came before it holds.
    /// </summary>
    /// <param name="codes">The style's codes, separated by ';'.</param>
    /// <returns>
    /// The SGR parameters fd prints between <c>ESC[</c> and <c>m</c>; empty for a style that sets nothing, such as
    /// <c>39</c>; or <see langword="null"/> for no style at all: <c>0</c>, <c>00</c>, nothing, or a code that is not
    /// a number from 0 to 255.
    /// </returns>
    public static string? Parse(string codes)
    {
        ArgumentNullException.ThrowIfNull(codes);
        if (NoStyle.Contains(codes) || ParseNumbers(codes) is not byte[] numbers)
        {
            return null;
        }

        StyleState state = new();
        for (int index = 0; index < numbers.Length;)
        {
            index = state.Apply(numbers, index);
        }

        return state.Render();
    }

    private static byte[]? ParseNumbers(string codes)
    {
        string[] parts = codes.Split(';');
        byte[] numbers = new byte[parts.Length];
        for (int index = 0; index < parts.Length; index++)
        {
            // Rust reads one leading '+'.
            string digits = parts[index].StartsWith('+') ? parts[index][1..] : parts[index];
            if (!byte.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out numbers[index]))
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

        /// <summary>Applies the code at <paramref name="index"/> and returns the index of the next one to apply.</summary>
        public int Apply(byte[] numbers, int index)
        {
            int code = numbers[index];
            if (ExtendedColours.Contains(code))
            {
                return ApplyExtendedColour(numbers, index);
            }

            if (code <= 29)
            {
                ApplyAttribute(code);
            }
            else if (!ApplyForeground(code))
            {
                ApplyBackground(code);
            }

            return index + 1;
        }

        public string Render()
        {
            IEnumerable<string?> parameters = [.. attributes.Select(attribute => attribute.ToString(CultureInfo.InvariantCulture)), background, foreground];
            return string.Join(';', parameters.Where(parameter => parameter is not null));
        }

        private void ApplyAttribute(int code)
        {
            switch (code)
            {
                case 0:
                    attributes.Clear();
                    break;
                case <= 9:
                    _ = attributes.Add(code == 6 ? 5 : code);
                    break;
                case 22:
                    _ = attributes.Remove(1);
                    _ = attributes.Remove(2);
                    break;
                case > 22:
                    _ = attributes.Remove(code - 20);
                    break;
            }
        }

        // Codes up to 29 are attributes, so a code here is at least 30.
        private bool ApplyForeground(int code)
        {
            if (code <= 37)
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
            if (code <= 47)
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
            int next = index + ExtendedColourLength(numbers, index);
            if (next == index || next > numbers.Length)
            {
                return numbers.Length;
            }

            string colour = string.Join(';', numbers[index..next]);
            if (numbers[index] == Foreground)
            {
                foreground = colour;
            }
            else if (numbers[index] == Background)
            {
                background = colour;
            }

            // fd reads an underline colour and prints none.
            return next;
        }

        private static int ExtendedColourLength(byte[] numbers, int index) => numbers.ElementAtOrDefault(index + 1) switch
        {
            5 => 3,
            2 => 5,
            _ => 0,
        };
    }
}
