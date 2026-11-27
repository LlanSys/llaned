using System.Text;
using LE.Application.Features.AcademicRegistry.Rosters.Contracts;
using LE.Domain.Features.AcademicRegistry.Common;
using LE.SharedKernel.Features.AcademicRegistry.Rosters;

namespace LE.Infrastructure.Features.AcademicRegistry.RosterImport;

/// <summary>
/// Hand-written RFC 4180 reader for roster files: UTF-8 (a byte order mark is allowed), comma separated,
/// double-quoted fields with doubled quotes, CRLF, LF or CR line breaks, and line breaks inside quotes.
/// The first record must be the header <see cref="RosterCsvFormat.Header"/>.
/// </summary>
public sealed class CsvRosterParser : IRosterFileParser
{
    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    public async Task<RosterParseResult> ParseAsync(Stream content, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(content);
        var bytes = await ReadLimitedAsync(content, cancellationToken).ConfigureAwait(false);

        if (bytes is null)
        {
            return RosterParseResult.Refused("The file is larger than 2 MB.");
        }

        string text;

        try
        {
            var offset = bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF ? 3 : 0;
            text = StrictUtf8.GetString(bytes, offset, bytes.Length - offset);
        }
        catch (DecoderFallbackException)
        {
            return RosterParseResult.Refused("Save the file as UTF-8 CSV and try again.");
        }

        return Parse(text);
    }

    public static RosterParseResult Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var records = new List<(int Line, List<string> Fields)>();
        var error = ReadRecords(text, records);

        if (error is not null)
        {
            return RosterParseResult.Refused(error);
        }

        var dataStart = records.FindIndex(record => !IsBlank(record.Fields));

        if (dataStart < 0 || !IsHeader(records[dataStart].Fields))
        {
            return RosterParseResult.Refused($"The first row must be the header {RosterCsvFormat.Header}.");
        }

        var rows = new List<RosterFileRow>();
        var firstSeen = new Dictionary<string, int>(StringComparer.Ordinal);

        foreach (var (line, fields) in records.Skip(dataStart + 1))
        {
            if (IsBlank(fields))
            {
                continue;
            }

            if (rows.Count == RosterCsvFormat.MaxRows)
            {
                return RosterParseResult.Refused($"The file has more than {RosterCsvFormat.MaxRows} student rows.");
            }

            if (fields.Count != RosterCsvFormat.Columns.Count)
            {
                rows.Add(new RosterFileRow(line, Field(fields, 0), Field(fields, 1), null, null,
                    $"Expected {RosterCsvFormat.Columns.Count} columns but found {fields.Count}."));

                continue;
            }

            var registration = fields[0].Trim();
            var normalized = AcademicCode.Normalize(registration);
            string? duplicate = null;

            if (normalized.Length > 0)
            {
                if (firstSeen.TryGetValue(normalized, out var earlier))
                {
                    duplicate = $"Registration number repeats line {earlier}.";
                }
                else
                {
                    firstSeen[normalized] = line;
                }
            }

            rows.Add(new RosterFileRow(line, registration, fields[1].Trim(), Optional(fields[2]), Optional(fields[3]), duplicate));
        }

        return rows.Count == 0 ? RosterParseResult.Refused("The file has no student rows.") : new RosterParseResult(rows, null);
    }

    private static string? ReadRecords(string text, List<(int Line, List<string> Fields)> records)
    {
        var fields = new List<string>();
        var field = new StringBuilder();
        var line = 1;
        var recordLine = 1;
        var inQuotes = false;
        var quotedField = false;
        var index = 0;

        while (index < text.Length)
        {
            var character = text[index];

            if (inQuotes)
            {
                if (character == '"')
                {
                    if (index + 1 < text.Length && text[index + 1] == '"')
                    {
                        field.Append('"');
                        index += 2;
                        continue;
                    }

                    inQuotes = false;
                    index++;
                    continue;
                }

                if (character == '\n' || (character == '\r' && (index + 1 >= text.Length || text[index + 1] != '\n')))
                {
                    line++;
                }

                field.Append(character);
                index++;
                continue;
            }

            switch (character)
            {
                case '"' when field.Length == 0 && !quotedField:
                    inQuotes = true;
                    quotedField = true;
                    index++;
                    break;
                case '"':
                    return $"Line {line} has a quote inside an unquoted value. Wrap the value in double quotes.";
                case ',':
                    fields.Add(field.ToString());
                    field.Clear();
                    quotedField = false;
                    index++;
                    break;
                case '\r':
                case '\n':
                    fields.Add(field.ToString());
                    field.Clear();
                    quotedField = false;
                    records.Add((recordLine, fields));
                    fields = [];
                    index += character == '\r' && index + 1 < text.Length && text[index + 1] == '\n' ? 2 : 1;
                    line++;
                    recordLine = line;
                    break;
                default:
                    if (quotedField)
                    {
                        if (char.IsWhiteSpace(character))
                        {
                            index++;
                            break;
                        }

                        return $"Line {line} has text after a closing quote.";
                    }

                    field.Append(character);
                    index++;
                    break;
            }
        }

        if (inQuotes)
        {
            return $"A quoted value starting on line {recordLine} is not closed.";
        }

        if (field.Length > 0 || fields.Count > 0 || quotedField)
        {
            fields.Add(field.ToString());
            records.Add((recordLine, fields));
        }

        return null;
    }

    private static async Task<byte[]?> ReadLimitedAsync(Stream content, CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;

        while ((read = await content.ReadAsync(chunk, cancellationToken).ConfigureAwait(false)) > 0)
        {
            if (buffer.Length + read > RosterCsvFormat.MaxBytes)
            {
                return null;
            }

            await buffer.WriteAsync(chunk.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
        }

        return buffer.ToArray();
    }

    private static bool IsHeader(List<string> fields)
    {
        return fields.Count == RosterCsvFormat.Columns.Count
            && fields.Select(value => value.Trim()).SequenceEqual(RosterCsvFormat.Columns, StringComparer.OrdinalIgnoreCase);
    }

    private static bool IsBlank(List<string> fields)
    {
        return fields.All(string.IsNullOrWhiteSpace);
    }

    private static string Field(List<string> fields, int index)
    {
        return index < fields.Count ? fields[index].Trim() : string.Empty;
    }

    private static string? Optional(string value)
    {
        var trimmed = value.Trim();
        return trimmed.Length == 0 ? null : trimmed;
    }
}
