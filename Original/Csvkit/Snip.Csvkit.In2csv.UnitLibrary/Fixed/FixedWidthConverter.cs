using System.Numerics;
using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.In2csv.Fixed;

/// <summary>
/// csvkit 2.2.0's <c>fixed2csv</c> streaming to standard output (<c>csvkit/convert/fixed.py</c> lines 9-58) with
/// its <c>FixedWidthReader</c> and <c>FixedWidthRowParser</c> (lines 61-134): the schema's column names, then each
/// line's fields cut from it by start and length and stripped.
/// </summary>
internal static class FixedWidthConverter
{
    /// <summary>
    /// Writes the CSV: agate's writer with no writer arguments (so <c>-l</c> adds nothing), the schema read only
    /// once the first row is due, and the input's lines read only after the header row is written.
    /// </summary>
    /// <param name="lines">The input's lines after the <c>-K</c> skipped ones.</param>
    /// <param name="schemaLines">The schema file's lines.</param>
    /// <param name="fieldSizeLimit">The <c>-z</c> limit the schema reader keeps.</param>
    /// <param name="output">Standard output.</param>
    /// <exception cref="PythonException">The schema has no header (<c>StopIteration</c>), lacks a required column, or a row does not decode (<c>ValueError</c>).</exception>
    public static void Convert(IEnumerable<string> lines, IEnumerable<string> schemaLines, long? fieldSizeLimit, TextWriter output)
    {
        IReadOnlyList<FixedWidthField> fields = ReadSchema(schemaLines, fieldSizeLimit);
        AgateCsvWriter writer = new(output, new CsvDialectOptions());
        writer.WriteRow(fields.Select(field => field.Name));
        foreach (string line in lines)
        {
            writer.WriteRow(fields.Select(field => (object?)Cut(line, field)));
        }
    }

    /// <summary><c>FixedWidthRowParser.__init__</c> (lines 84-92): the header decoded, then each row as a field, its errors numbered from line 2.</summary>
    private static List<FixedWidthField> ReadSchema(IEnumerable<string> schemaLines, long? fieldSizeLimit)
    {
        AgateCsvReader reader = new(schemaLines, new CsvDialectOptions(), fieldSizeLimit);
        IReadOnlyList<object?> header = reader.ReadRow() ?? throw new PythonException("StopIteration", string.Empty);
        FixedWidthSchemaDecoder decoder = new(header);
        List<FixedWidthField> fields = [];
        int index = 0;
        for (IReadOnlyList<object?>? row = reader.ReadRow(); row is not null; row = reader.ReadRow(), index++)
        {
            try
            {
                fields.Add(decoder.Decode(row));
            }
            catch (PythonException error)
            {
                throw new PythonException("ValueError", $"Error reading schema at line {index + 2}: {error.Message}");
            }
        }

        return fields;
    }

    /// <summary><c>line[field.start:field.start + field.length].strip()</c>, in code points with Python's slice bounds.</summary>
    private static string Cut(string line, FixedWidthField field)
    {
        int[] codePoints = [.. EnumerateCodePoints(line)];
        int start = SliceBound(field.Start, codePoints.Length);
        int stop = SliceBound(field.Start + field.Length, codePoints.Length);
        string slice = stop <= start ? string.Empty : string.Concat(codePoints[start..stop].Select(char.ConvertFromUtf32));
        return PythonStrip.Strip(slice);
    }

    private static int SliceBound(BigInteger index, int length)
    {
        BigInteger bound = index.Sign < 0 ? index + length : index;
        return (int)BigInteger.Clamp(bound, BigInteger.Zero, length);
    }

    private static IEnumerable<int> EnumerateCodePoints(string text)
    {
        for (int index = 0; index < text.Length; index++)
        {
            bool pair = char.IsSurrogatePair(text, index);
            yield return pair ? char.ConvertToUtf32(text, index) : text[index];
            index += pair ? 1 : 0;
        }
    }

}
