using System;
using System.Collections.Generic;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Making.App.Services;

/// <summary>
/// KV 数据的 JSON 编解码器。
/// </summary>
/// <remarks>
/// JSON 顶层必须是对象，属性名对应 Word 书签名称，值支持字符串、数字、布尔值和 null。
/// 视觉上尽量与 Web API 的 <c>data</c> 字段保持一致，方便直接复用示例数据。
/// </remarks>
public static class KvJsonCodec
{
    private static readonly JsonDocumentOptions DocumentOptions = new()
    {
        AllowTrailingCommas = true,
        CommentHandling = JsonCommentHandling.Skip
    };

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    /// <summary>
    /// 把 JSON 对象解析为有序的 Key-Value 列表。
    /// </summary>
    /// <exception cref="KvJsonException">JSON 无效或包含不支持的值类型。</exception>
    public static IReadOnlyList<KeyValuePair<string, string>> Deserialize(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            throw new KvJsonException("JSON 内容为空，请提供形如 {\"字段名\":\"字段值\"} 的对象。");
        }

        JsonDocument document;

        try
        {
            document = JsonDocument.Parse(json, DocumentOptions);
        }
        catch (JsonException exception)
        {
            throw new KvJsonException($"JSON 格式错误：{exception.Message}", exception);
        }

        using (document)
        {
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                throw new KvJsonException("JSON 顶层必须是对象，属性名对应 Word 书签名称。");
            }

            var values = new List<KeyValuePair<string, string>>();
            var names = new HashSet<string>(StringComparer.Ordinal);

            foreach (var property in document.RootElement.EnumerateObject())
            {
                if (string.IsNullOrWhiteSpace(property.Name))
                {
                    throw new KvJsonException("JSON 中的字段名不能为空。");
                }

                if (!names.Add(property.Name))
                {
                    throw new KvJsonException($"JSON 中存在重复字段“{property.Name}”。");
                }

                values.Add(new KeyValuePair<string, string>(
                    property.Name,
                    ConvertValue(property)));
            }

            if (values.Count == 0)
            {
                throw new KvJsonException("JSON 对象中没有任何字段。");
            }

            return values;
        }
    }

    /// <summary>
    /// 把 Key-Value 列表序列化为带缩进的 JSON 对象。
    /// </summary>
    /// <exception cref="KvJsonException">存在重复字段。</exception>
    public static string Serialize(IEnumerable<KeyValuePair<string, string>> values)
    {
        ArgumentNullException.ThrowIfNull(values);

        var jsonObject = new JsonObject();

        foreach (var (name, value) in values)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new KvJsonException("字段名不能为空。");
            }

            if (jsonObject.ContainsKey(name))
            {
                throw new KvJsonException($"存在重复字段“{name}”。");
            }

            jsonObject[name] = value ?? string.Empty;
        }

        return jsonObject.ToJsonString(SerializerOptions);
    }

    private static string ConvertValue(JsonProperty property)
    {
        return property.Value.ValueKind switch
        {
            JsonValueKind.String => property.Value.GetString() ?? string.Empty,
            JsonValueKind.Number => property.Value.GetRawText(),
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            JsonValueKind.Null => string.Empty,
            _ => throw new KvJsonException(
                $"字段“{property.Name}”的值必须是字符串、数字、布尔值或 null，暂不支持嵌套对象或数组。")
        };
    }
}

/// <summary>
/// KV JSON 内容无效时抛出的异常。
/// </summary>
public sealed class KvJsonException : Exception
{
    public KvJsonException(string message)
        : base(message)
    {
    }

    public KvJsonException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
