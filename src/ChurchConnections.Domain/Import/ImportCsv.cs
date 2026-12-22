using System.Text;

namespace ChurchConnections.Domain.Import;

/// <summary>A CSV file read into its header row and its data rows.</summary>
/// <param name="Headers">The column names, trimmed, in order.</param>
/// <param name="Rows">Every data row. Each has exactly as many cells as there are headers, trimmed: a short row is padded with empty cells and extra cells are dropped.</param>
public sealed record CsvTable(IReadOnlyList<string> Headers, IReadOnlyList<IReadOnlyList<string>> Rows);

/// <summary>
/// Reads the Source system's export. Only the shape of a CSV file is understood here (commas, quotes, a byte order
/// mark, either line ending), never what the columns mean. The content is never logged.
/// </summary>
internal static class ImportCsv
{
    /// <summary>Reads a file, or says in plain words why it cannot be read.</summary>
    /// <param name="fileName">The file's name, which must end in .csv.</param>
    /// <param name="content">The file's bytes.</param>
    /// <returns>The table, or a problem. Exactly one is <see langword="null"/>.</returns>
    public static (CsvTable? Table, string? Problem) Read(string fileName, byte[] content)
    {
        if (!fileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
        {
            return (null, "That is not a CSV file. Export the people list as a CSV file and choose it.");
        }

        if (content.Length == 0 || content.All(b => b is (byte)' ' or (byte)'\r' or (byte)'\n' or (byte)'\t'))
        {
            return (null, "The file is empty. Export the people list again and choose the new file.");
        }

        // A zero byte never appears in text: this is a spreadsheet, a picture or a zipped file renamed to .csv.
        if (Array.IndexOf(content, (byte)0) >= 0)
        {
            return (null, "That is not a CSV file. It could not be read as text.");
        }

        var text = Decode(content);
        List<List<string>> records;
        try
        {
            records = Parse(text);
        }
        catch (FormatException)
        {
            return (null, "The file could not be read: a quoted value is never closed.");
        }

        if (records.Count == 0)
        {
            return (null, "The file is empty. Export the people list again and choose the new file.");
        }

        var headers = records[0].Select(h => h.Trim()).ToList();
        if (headers.Any(h => h.Length == 0))
        {
            return (null, "The first row must name every column, and one of its columns has no name.");
        }

        var repeated = headers.GroupBy(h => h, StringComparer.OrdinalIgnoreCase).FirstOrDefault(g => g.Count() > 1);
        if (repeated is not null)
        {
            return (null, $"The first row names the column \u201c{repeated.Key}\u201d more than once.");
        }

        var rows = records.Skip(1)
            .Select(record => (IReadOnlyList<string>)Enumerable.Range(0, headers.Count).Select(i => i < record.Count ? record[i].Trim() : "").ToList())
            .ToList();
        if (rows.Count == 0)
        {
            return (null, "The file has a header row but no people below it. Nothing would be brought in, and everyone would look missing.");
        }

        return (new CsvTable(headers, rows), null);
    }

    private static string Decode(byte[] content)
    {
        var bytes = content.AsSpan();
        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
        {
            bytes = bytes[3..];
        }

        try
        {
            return new UTF8Encoding(false, throwOnInvalidBytes: true).GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            // A spreadsheet's "CSV" is often in the old Windows code page; Latin-1 reads its letters well enough.
            return Encoding.Latin1.GetString(bytes);
        }
    }

    /// <summary>Splits text into records of cells. A quoted cell may hold commas, quotes (doubled) and line breaks. Blank lines are skipped.</summary>
    private static List<List<string>> Parse(string text)
    {
        var records = new List<List<string>>();
        var record = new List<string>();
        var cell = new StringBuilder();
        var inQuotes = false;
        var cellWasQuoted = false;

        void EndCell()
        {
            record.Add(cell.ToString());
            cell.Clear();
            cellWasQuoted = false;
        }

        void EndRecord()
        {
            var quoted = cellWasQuoted;
            EndCell();
            // A line with nothing on it is not a record. A line holding only quoted empties still is.
            if (record.Count > 1 || record[0].Length > 0 || quoted)
            {
                records.Add(record);
            }

            record = [];
        }

        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"')
                    {
                        cell.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    cell.Append(c);
                }

                continue;
            }

            switch (c)
            {
                case '"' when cell.Length == 0:
                    inQuotes = true;
                    cellWasQuoted = true;
                    break;
                case ',':
                    EndCell();
                    break;
                case '\r':
                    if (i + 1 < text.Length && text[i + 1] == '\n')
                    {
                        i++;
                    }

                    EndRecord();
                    break;
                case '\n':
                    EndRecord();
                    break;
                default:
                    cell.Append(c);
                    break;
            }
        }

        if (inQuotes)
        {
            throw new FormatException();
        }

        if (cell.Length > 0 || record.Count > 0 || cellWasQuoted)
        {
            EndRecord();
        }

        return records;
    }
}
