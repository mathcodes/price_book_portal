using Microsoft.VisualBasic.FileIO;
using System.Text;

namespace PriceBook.Web.Services;

public sealed record CsvPriceSheetRow(
    int LineNumber,
    string Sku,
    string Description,
    string UnitOfMeasure,
    string NewCost,
    string? Error = null);

public sealed class CsvImportException(string message) : Exception(message);

public sealed class CsvPriceSheetParser
{
    public const int MaximumRows = 5000;

    private static readonly string[] RequiredHeaders =
        ["Sku", "Description", "UnitOfMeasure", "NewCost"];

    public IReadOnlyList<CsvPriceSheetRow> Parse(Stream input)
    {
        using var reader = new StreamReader(input, Encoding.UTF8, true, 1024, leaveOpen: true);
        using var parser = new TextFieldParser(reader)
        {
            TextFieldType = FieldType.Delimited,
            HasFieldsEnclosedInQuotes = true,
            TrimWhiteSpace = false
        };
        parser.SetDelimiters(",");

        if (parser.EndOfData)
            throw new CsvImportException("The CSV file is empty.");

        string[] headers;
        try
        {
            headers = parser.ReadFields()?.Select(header => header.Trim()).ToArray()
                ?? throw new CsvImportException("The CSV file is missing its header row.");
        }
        catch (MalformedLineException)
        {
            throw new CsvImportException("The CSV header row is malformed.");
        }

        var headerIndexes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var index = 0; index < headers.Length; index++)
        {
            if (!headerIndexes.TryAdd(headers[index], index))
                throw new CsvImportException($"The CSV contains a duplicate '{headers[index]}' column.");
        }

        var missingHeaders = RequiredHeaders
            .Where(header => !headerIndexes.ContainsKey(header))
            .ToArray();
        if (missingHeaders.Length > 0)
            throw new CsvImportException($"Required CSV columns are missing: {string.Join(", ", missingHeaders)}.");

        var rows = new List<CsvPriceSheetRow>();
        while (!parser.EndOfData)
        {
            var lineNumber = checked((int)parser.LineNumber);
            string[]? fields;
            try
            {
                fields = parser.ReadFields();
            }
            catch (MalformedLineException exception)
            {
                throw new CsvImportException($"The CSV is malformed near line {exception.LineNumber}.");
            }

            if (fields is null || fields.All(string.IsNullOrWhiteSpace))
                continue;

            if (rows.Count == MaximumRows)
                throw new CsvImportException($"A price sheet may contain no more than {MaximumRows} rows.");

            string Field(string name)
            {
                var index = headerIndexes[name];
                return index < fields.Length ? fields[index] : string.Empty;
            }

            var error = fields.Length == headers.Length
                ? null
                : $"Expected {headers.Length} columns but found {fields.Length}.";

            rows.Add(new CsvPriceSheetRow(
                lineNumber,
                Field("Sku"),
                Field("Description"),
                Field("UnitOfMeasure"),
                Field("NewCost"),
                error));
        }

        if (rows.Count == 0)
            throw new CsvImportException("The CSV must contain at least one product row.");

        return rows;
    }
}
