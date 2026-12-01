using System.Globalization;
using System.Text;
using System.Text.Json;
using Amazon.Runtime.Documents;

namespace LE.Infrastructure.Features.Grading.Models;

/// <summary>Converts between JSON and the AWS SDK's Document type used by Converse tool schemas and tool inputs.</summary>
internal static class BedrockDocuments
{
    public static Document FromJson(JsonElement element)
    {
        return element.ValueKind switch
        {
            JsonValueKind.Object => new Document(element.EnumerateObject().ToDictionary(property => property.Name, property => FromJson(property.Value))),
            JsonValueKind.Array => new Document(element.EnumerateArray().Select(FromJson).ToList()),
            JsonValueKind.String => new Document(element.GetString()),
            JsonValueKind.Number when element.TryGetInt64(out var whole) => new Document(whole),
            JsonValueKind.Number => new Document(element.GetDouble()),
            JsonValueKind.True => new Document(true),
            JsonValueKind.False => new Document(false),
            _ => new Document()
        };
    }

    public static string ToJson(Document document)
    {
        using var buffer = new MemoryStream();

        using (var writer = new Utf8JsonWriter(buffer))
        {
            Write(writer, document);
        }

        return Encoding.UTF8.GetString(buffer.ToArray());
    }

    private static void Write(Utf8JsonWriter writer, Document document)
    {
        if (document.IsDictionary())
        {
            writer.WriteStartObject();

            foreach (var (key, value) in document.AsDictionary())
            {
                writer.WritePropertyName(key);
                Write(writer, value);
            }

            writer.WriteEndObject();
        }
        else if (document.IsList())
        {
            writer.WriteStartArray();

            foreach (var item in document.AsList())
            {
                Write(writer, item);
            }

            writer.WriteEndArray();
        }
        else if (document.IsString())
        {
            writer.WriteStringValue(document.AsString());
        }
        else if (document.IsBool())
        {
            writer.WriteBooleanValue(document.AsBool());
        }
        else if (document.IsInt())
        {
            writer.WriteNumberValue(document.AsInt());
        }
        else if (document.IsLong())
        {
            writer.WriteNumberValue(document.AsLong());
        }
        else if (document.IsDouble())
        {
            writer.WriteRawValue(document.AsDouble().ToString("R", CultureInfo.InvariantCulture));
        }
        else
        {
            writer.WriteNullValue();
        }
    }
}
