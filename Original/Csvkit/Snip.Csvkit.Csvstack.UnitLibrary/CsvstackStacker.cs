using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Arguments.Common;
using Snip.Csvkit.Arguments.Common.WindowsArgumentExpansion;

namespace Snip.Csvkit.Csvstack;

/// <summary>
/// The two passes of csvstack's <c>main</c> (<c>csvkit/utilities/csvstack.py</c> lines 58-145). The first reads
/// each file's header (with <c>-H</c>, only the first file's first row) to build the output's header; the second
/// reopens each file and writes its rows. Standard input cannot be reopened, so its header (or, with <c>-H</c>,
/// its first row) is kept from the first pass, and its lines are not skipped twice.
/// </summary>
/// <param name="values">The parsed arguments.</param>
/// <param name="readerArguments">The reader's keyword arguments.</param>
/// <param name="standardInput">Standard input, shared by every open of it.</param>
/// <param name="openFile">Opens a file for reading.</param>
/// <param name="windowsPaths">Whether <c>--filenames</c> reads paths as <c>ntpath</c> does (CPython on Windows) rather than <c>posixpath</c>.</param>
internal sealed class CsvstackStacker(CommonArguments values, CsvReaderArguments readerArguments, CsvstackInput standardInput, Func<string, Stream> openFile, bool windowsPaths)
{
    private readonly IReadOnlyList<string> inputPaths = CsvstackArguments.InputPaths(values);
    private readonly IReadOnlyList<string>? groups = CsvstackArguments.Groups(values);
    private readonly bool hasGroups = values.GetAttribute("groups") is not null || CommonArguments.IsTrue(values.GetAttribute("group_by_filenames"));
    private readonly object? groupName = values.GetAttribute("group_name") is string { Length: > 0 } name ? name : "group";
    private readonly bool useFieldNames = !CommonArguments.IsTrue(values.GetAttribute("no_header_row"));
    private readonly BigInteger skipLines = (BigInteger)values.GetAttribute("skip_lines")!;
    private readonly string encoding = (string)values.GetAttribute("encoding")!;
    private List<object?> headers = [];
    private IReadOnlyList<object?>? standardInputFieldNames = [];
    private IReadOnlyList<object?> standardInputFirstRow = [];

    /// <summary>Reads the headers, then writes the header row and every file's rows to <paramref name="output"/>.</summary>
    /// <param name="output">Standard output.</param>
    /// <param name="lineNumbers">Whether <c>-l</c> asks for a <c>line_number</c> column.</param>
    public void Stack(TextWriter output, bool lineNumbers)
    {
        ReadHeaders();
        if (hasGroups)
        {
            headers.Insert(0, groupName);
        }

        if (useFieldNames)
        {
            AgateCsvDictWriter writer = new(output, headers, lineNumbers);
            writer.WriteHeader();
            StackDictionaries(writer);
        }
        else
        {
            AgateCsvWriter writer = new(output, new CsvDialectOptions(), lineNumbers);
            writer.WriteRow(headers);
            StackRows(writer);
        }
    }

    /// <summary>
    /// <c>os.path.basename</c> (csvstack.py line 119): what follows the last <c>/</c>; with <c>ntpath</c>, what follows
    /// the last <c>/</c> or <c>\</c> after a drive or UNC share.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <param name="windowsPaths">Whether to split as <c>ntpath</c> does rather than <c>posixpath</c>.</param>
    /// <returns>The file name.</returns>
    internal static string Basename(string path, bool windowsPaths) =>
        windowsPaths ? NtPath.Split(path).Tail : path[(path.LastIndexOf('/') + 1)..];

    private static bool IsStandardInputPath(string path) => path.Length == 0 || path == "-";

    /// <summary>The first pass (csvstack.py lines 70-99).</summary>
    private void ReadHeaders()
    {
        foreach (string path in inputPaths)
        {
            CsvstackInput input = OpenFirstPass(path);
            bool fileIsStandardInput = path == "-";
            input.SkipLines(skipLines);
            if (!useFieldNames)
            {
                ReadFirstRow(input, fileIsStandardInput);
                return;
            }

            ReadFieldNames(input, fileIsStandardInput);
        }
    }

    private void ReadFieldNames(CsvstackInput input, bool fileIsStandardInput)
    {
        IReadOnlyList<object?>? fieldNames = new CsvDictReader(CreateCsvReader(input.OpenLines())).FieldNames;
        foreach (object? field in fieldNames ?? [])
        {
            if (!headers.Contains(field))
            {
                headers.Add(field);
            }
        }

        if (fileIsStandardInput)
        {
            standardInputFieldNames = fieldNames;
        }
        else
        {
            input.Close();
        }
    }

    private void ReadFirstRow(CsvstackInput input, bool fileIsStandardInput)
    {
        IReadOnlyList<object?> row = readerArguments.CreateReader(input.OpenLines()).ReadRow() ?? [];
        headers = [.. DefaultHeaders.Make(row.Count).Names];
        if (fileIsStandardInput)
        {
            standardInputFirstRow = row;
        }
        else
        {
            input.Close();
        }
    }

    /// <summary><c>_open_input_file(path)</c> in the first pass, which reconfigures standard input's encoding.</summary>
    private CsvstackInput OpenFirstPass(string path)
    {
        if (IsStandardInputPath(path))
        {
            standardInput.Reconfigure();
        }

        return OpenSecondPass(path);
    }

    /// <summary><c>_open_input_file(path, opened=True)</c>.</summary>
    private CsvstackInput OpenSecondPass(string path) =>
        IsStandardInputPath(path) ? standardInput : CsvstackInput.File(path, encoding, openFile);

    private CsvReader CreateCsvReader(IEnumerable<string> lines) =>
        new(lines, CsvDialect.Create(readerArguments.Options), readerArguments.FieldSizeLimit ?? CsvReader.DefaultFieldSizeLimit);

    /// <summary>
    /// Opens the file at <paramref name="index"/> for the second pass (csvstack.py lines 111-123): its group, and
    /// its lines after <c>-K</c> unless it is standard input, whose lines the first pass skipped.
    /// </summary>
    private (CsvstackInput Input, object? Group, IEnumerable<string> Lines) OpenForRows(int index)
    {
        string path = inputPaths[index];
        CsvstackInput input = OpenSecondPass(path);
        object? group = hasGroups ? groups?[index] ?? Basename(input.Name, windowsPaths) : null;
        if (path != "-")
        {
            input.SkipLines(skipLines);
        }

        return (input, group, input.OpenLines());
    }

    /// <summary>The second pass with header rows (csvstack.py lines 111-145).</summary>
    private void StackDictionaries(AgateCsvDictWriter writer)
    {
        for (int index = 0; index < inputPaths.Count; index++)
        {
            (CsvstackInput input, object? group, IEnumerable<string> lines) = OpenForRows(index);
            CsvDictReader rows = new(CreateCsvReader(lines), inputPaths[index] == "-" ? standardInputFieldNames : null);
            while (rows.ReadRow() is { } row)
            {
                List<KeyValuePair<object?, object?>> stacked = [.. row];
                if (hasGroups)
                {
                    AgateCsvDictWriter.Assign(stacked, groupName, group);
                }

                writer.WriteRow(stacked);
            }

            input.Close();
        }
    }

    /// <summary>The second pass with <c>-H</c> (csvstack.py lines 111-145).</summary>
    private void StackRows(AgateCsvWriter writer)
    {
        for (int index = 0; index < inputPaths.Count; index++)
        {
            (CsvstackInput input, object? group, IEnumerable<string> lines) = OpenForRows(index);
            AgateCsvReader rows = readerArguments.CreateReader(lines);
            if (inputPaths[index] == "-" && standardInputFirstRow.Count > 0)
            {
                writer.WriteRow(standardInputFirstRow);
            }

            while (rows.ReadRow() is { } row)
            {
                writer.WriteRow(hasGroups ? [group, .. row] : row);
            }

            input.Close();
        }
    }
}
