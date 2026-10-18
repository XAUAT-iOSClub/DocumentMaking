using System.Globalization;
using System.IO.Compression;
using System.Text.Json;
using System.Xml;
using Jerky.Core;
using Jerky.Extension;
using Microsoft.Extensions.Options;

namespace Making.WebApi.Services;

/// <summary>
/// 基于 <see cref="JerkyEngine"/> 的 Word 书签插值服务。
/// </summary>
public sealed class WordInterpolationService : IWordInterpolationService
{
    private const string DocumentPartPath = "word/document.xml";
    private const string ContentTypesPartPath = "[Content_Types].xml";

    private readonly WordInterpolationOptions _options;
    private readonly ILogger<WordInterpolationService> _logger;

    public WordInterpolationService(
        IOptions<WordInterpolationOptions> options,
        ILogger<WordInterpolationService> logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);

        _options = options.Value;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<WordInterpolationResult> InterpolateAsync(
        Stream templateContent,
        string templateFileName,
        long templateLength,
        string jsonData,
        bool trimNumber = true,
        bool strict = false,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(templateContent);

        ValidateTemplateMetadata(templateFileName, templateLength);

        var values = ParseJsonData(jsonData);

        var (workDirectory, templatePath) = await CopyTemplateToTempAsync(
            templateContent,
            templateLength,
            cancellationToken);

        try
        {
            ValidateDocxPackage(templatePath);

            var outputPath = Path.Combine(workDirectory, "output.docx");
            File.Copy(templatePath, outputPath);

            var engine = new JerkyEngine(outputPath)
            {
                TrimNumber = trimNumber
            };

            var bookmarks = await GetBookmarkNamesAsync(engine);
            var fields = BuildFieldNames(bookmarks, trimNumber);
            var missingFields = fields
                .Where(field => !values.ContainsKey(field))
                .OrderBy(field => field, StringComparer.Ordinal)
                .ToArray();

            if (strict && missingFields.Length > 0)
            {
                throw new MissingInterpolationValuesException(missingFields);
            }

            var replacements = values.ToDictionary(
                pair => pair.Key,
                pair => (object)(pair.Value ?? string.Empty),
                StringComparer.Ordinal);

            var replacedCount = await ReplaceBookmarksAsync(engine, replacements);
            var content = await File.ReadAllBytesAsync(outputPath, cancellationToken);

            _logger.LogInformation(
                "Word 插值完成：书签 {BookmarkCount} 个，逻辑字段 {FieldCount} 个，替换 {ReplacedCount} 处，缺少值 {MissingFieldCount} 个。",
                bookmarks.Count,
                fields.Count,
                replacedCount,
                missingFields.Length);

            return new WordInterpolationResult(
                content,
                BuildOutputFileName(templateFileName),
                bookmarks.Count,
                fields.Count,
                replacedCount,
                missingFields);
        }
        finally
        {
            TryDeleteWorkDirectory(workDirectory);
        }
    }

    /// <inheritdoc />
    public async Task<WordTemplateInfo> InspectAsync(
        Stream templateContent,
        string templateFileName,
        long templateLength,
        bool trimNumber = true,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(templateContent);

        ValidateTemplateMetadata(templateFileName, templateLength);

        var (workDirectory, templatePath) = await CopyTemplateToTempAsync(
            templateContent,
            templateLength,
            cancellationToken);

        try
        {
            ValidateDocxPackage(templatePath);

            var engine = new JerkyEngine(templatePath)
            {
                TrimNumber = trimNumber
            };

            var bookmarks = await GetBookmarkNamesAsync(engine);
            var fields = BuildFieldNames(bookmarks, trimNumber);

            return new WordTemplateInfo(
                trimNumber,
                bookmarks.Count,
                fields.Count,
                bookmarks,
                fields);
        }
        finally
        {
            TryDeleteWorkDirectory(workDirectory);
        }
    }

    private void ValidateTemplateMetadata(string templateFileName, long templateLength)
    {
        var fileName = GetFileName(templateFileName);

        if (string.IsNullOrWhiteSpace(fileName))
        {
            throw new InvalidWordTemplateException("模板文件名不能为空。");
        }

        if (!string.Equals(Path.GetExtension(fileName), ".docx", StringComparison.OrdinalIgnoreCase))
        {
            throw new UnsupportedWordTemplateException(
                $"仅支持 .docx 格式的 Word 模板，当前文件为 \"{fileName}\"。");
        }

        if (templateLength <= 0)
        {
            throw new InvalidWordTemplateException("模板文件为空。");
        }

        if (templateLength > _options.MaxTemplateSizeBytes)
        {
            throw new WordInterpolationTooLargeException(
                $"模板文件不能超过 {FormatBytes(_options.MaxTemplateSizeBytes)}。");
        }
    }

    private IReadOnlyDictionary<string, string?> ParseJsonData(string jsonData)
    {
        if (string.IsNullOrWhiteSpace(jsonData))
        {
            throw new InvalidInterpolationDataException(
                "data 不能为空，必须是 JSON 对象，例如 {\"字段名\":\"字段值\"}。");
        }

        if (jsonData.Length > _options.MaxJsonLength)
        {
            throw new WordInterpolationTooLargeException(
                $"JSON 数据不能超过 {FormatBytes(_options.MaxJsonLength)}。");
        }

        try
        {
            using var document = JsonDocument.Parse(
                jsonData,
                new JsonDocumentOptions
                {
                    AllowTrailingCommas = true,
                    CommentHandling = JsonCommentHandling.Skip
                });

            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidInterpolationDataException(
                    "data 必须是 JSON 对象，属性名对应 Word 书签名称。");
            }

            var values = new Dictionary<string, string?>(StringComparer.Ordinal);

            foreach (var property in document.RootElement.EnumerateObject())
            {
                if (string.IsNullOrWhiteSpace(property.Name))
                {
                    throw new InvalidInterpolationDataException("data 中存在空字段名。");
                }

                if (!values.TryAdd(property.Name, ConvertJsonValue(property)))
                {
                    throw new InvalidInterpolationDataException(
                        $"data 中存在重复字段 \"{property.Name}\"。");
                }
            }

            return values;
        }
        catch (JsonException exception)
        {
            throw new InvalidInterpolationDataException(
                $"data 不是合法的 JSON：{exception.Message}",
                exception);
        }
    }

    private static string ConvertJsonValue(JsonProperty property)
    {
        return property.Value.ValueKind switch
        {
            JsonValueKind.String => property.Value.GetString() ?? string.Empty,
            JsonValueKind.Number => property.Value.GetRawText(),
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            JsonValueKind.Null => string.Empty,
            _ => throw new InvalidInterpolationDataException(
                $"字段 \"{property.Name}\" 的值必须是字符串、数字、布尔值或 null，不支持数组或对象。")
        };
    }

    private async Task<(string WorkDirectory, string TemplatePath)> CopyTemplateToTempAsync(
        Stream templateContent,
        long templateLength,
        CancellationToken cancellationToken)
    {
        var workRoot = Path.Combine(Path.GetTempPath(), "DocumentMaking", "word-interpolation");
        Directory.CreateDirectory(workRoot);

        var workDirectory = Path.Combine(workRoot, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workDirectory);

        var templatePath = Path.Combine(workDirectory, "template.docx");

        try
        {
            if (templateContent.CanSeek)
            {
                templateContent.Position = 0;
            }

            await using (var fileStream = new FileStream(
                             templatePath,
                             FileMode.CreateNew,
                             FileAccess.Write,
                             FileShare.None,
                             bufferSize: 81920,
                             FileOptions.Asynchronous | FileOptions.SequentialScan))
            {
                await templateContent.CopyToAsync(fileStream, cancellationToken);
            }

            var actualLength = new FileInfo(templatePath).Length;

            if (actualLength <= 0)
            {
                throw new InvalidWordTemplateException("模板文件为空。");
            }

            if (actualLength > _options.MaxTemplateSizeBytes)
            {
                throw new WordInterpolationTooLargeException(
                    $"模板文件不能超过 {FormatBytes(_options.MaxTemplateSizeBytes)}。");
            }

            if (templateLength > 0 && actualLength != templateLength)
            {
                _logger.LogDebug(
                    "上传文件声明长度为 {DeclaredLength}，实际读取长度为 {ActualLength}。",
                    templateLength,
                    actualLength);
            }

            return (workDirectory, templatePath);
        }
        catch
        {
            TryDeleteWorkDirectory(workDirectory);
            throw;
        }
    }

    private static void ValidateDocxPackage(string templatePath)
    {
        try
        {
            using var archive = ZipFile.OpenRead(templatePath);

            if (archive.GetEntry(ContentTypesPartPath) is null)
            {
                throw new InvalidWordTemplateException(
                    "模板缺少 [Content_Types].xml，不是完整的 Word .docx 文件。");
            }

            if (archive.GetEntry(DocumentPartPath) is null)
            {
                throw new InvalidWordTemplateException(
                    "模板缺少 word/document.xml，不是有效的 Word .docx 文件。");
            }
        }
        catch (InvalidDataException exception)
        {
            throw new InvalidWordTemplateException(
                "模板不是有效的 .docx（ZIP）文件。",
                exception);
        }
    }

    private static async Task<IReadOnlyList<string>> GetBookmarkNamesAsync(JerkyEngine engine)
    {
        try
        {
            return await engine.GetBookmarkNamesAsync();
        }
        catch (Exception exception) when (IsInvalidDocumentException(exception))
        {
            throw new InvalidWordTemplateException(
                $"无法读取模板中的书签：{exception.Message}",
                exception);
        }
    }

    private static async Task<int> ReplaceBookmarksAsync(
        JerkyEngine engine,
        IDictionary<string, object> replacements)
    {
        try
        {
            return await engine.ReplaceBookmarksAsync(replacements);
        }
        catch (Exception exception) when (IsInvalidDocumentException(exception))
        {
            throw new InvalidWordTemplateException(
                $"无法写入模板书签：{exception.Message}",
                exception);
        }
    }

    private static bool IsInvalidDocumentException(Exception exception)
    {
        return exception is XmlException
            or InvalidDataException
            or FileFormatException
            or EndOfStreamException
            or ArgumentException
            or InvalidOperationException;
    }

    private static List<string> BuildFieldNames(
        IReadOnlyList<string> bookmarkNames,
        bool trimNumber)
    {
        var fields = new List<string>(bookmarkNames.Count);
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var bookmarkName in bookmarkNames)
        {
            var fieldName = trimNumber
                ? bookmarkName.RemoveTrailingDigits()
                : bookmarkName;

            if (seen.Add(fieldName))
            {
                fields.Add(fieldName);
            }
        }

        return fields;
    }

    private static string BuildOutputFileName(string templateFileName)
    {
        var fileName = GetFileName(templateFileName);
        var baseName = Path.GetFileNameWithoutExtension(fileName);

        if (string.IsNullOrWhiteSpace(baseName))
        {
            baseName = "document";
        }

        var invalidChars = Path.GetInvalidFileNameChars();
        var sanitized = new string(
            baseName
                .Select(character => invalidChars.Contains(character) ? '_' : character)
                .ToArray())
            .Trim();

        if (string.IsNullOrWhiteSpace(sanitized))
        {
            sanitized = "document";
        }

        return $"{sanitized}-已生成.docx";
    }

    /// <summary>
    /// 浏览器通常只发送文件名，但不同平台的分隔符可能不同，这里统一处理。
    /// </summary>
    private static string GetFileName(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return string.Empty;
        }

        var normalized = path.Replace('\\', '/');
        var separatorIndex = normalized.LastIndexOf('/');

        return separatorIndex >= 0
            ? normalized[(separatorIndex + 1)..]
            : normalized;
    }

    private static string FormatBytes(long bytes)
    {
        return bytes.ToString("N0", CultureInfo.InvariantCulture) + " 字节";
    }

    private void TryDeleteWorkDirectory(string workDirectory)
    {
        try
        {
            if (Directory.Exists(workDirectory))
            {
                Directory.Delete(workDirectory, recursive: true);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "清理 Word 插值临时目录 {WorkDirectory} 失败。", workDirectory);
        }
    }
}
