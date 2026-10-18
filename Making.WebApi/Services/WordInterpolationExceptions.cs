using Microsoft.AspNetCore.Http;

namespace Making.WebApi.Services;

/// <summary>
/// Word 文档插值过程中的可预期异常。
/// </summary>
public abstract class WordInterpolationException : Exception
{
    protected WordInterpolationException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }

    /// <summary>
    /// 稳定的错误代码，供客户端判断错误类型。
    /// </summary>
    public abstract string Code { get; }

    /// <summary>
    /// 对应的 HTTP 状态码。
    /// </summary>
    public abstract int StatusCode { get; }

    /// <summary>
    /// 返回给客户端的错误标题。
    /// </summary>
    public abstract string Title { get; }
}

/// <summary>
/// 上传的文件不是 <c>.docx</c>。
/// </summary>
public sealed class UnsupportedWordTemplateException : WordInterpolationException
{
    public UnsupportedWordTemplateException(string message)
        : base(message)
    {
    }

    public override string Code => "document.unsupported_type";
    public override int StatusCode => StatusCodes.Status415UnsupportedMediaType;
    public override string Title => "不支持的文档格式";
}

/// <summary>
/// 上传的文件不是有效、可读取的 Word 文档。
/// </summary>
public sealed class InvalidWordTemplateException : WordInterpolationException
{
    public InvalidWordTemplateException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }

    public override string Code => "document.invalid_template";
    public override int StatusCode => StatusCodes.Status400BadRequest;
    public override string Title => "无法读取 Word 模板";
}

/// <summary>
/// 传入的 JSON 插值数据无效。
/// </summary>
public sealed class InvalidInterpolationDataException : WordInterpolationException
{
    public InvalidInterpolationDataException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }

    public override string Code => "document.invalid_data";
    public override int StatusCode => StatusCodes.Status400BadRequest;
    public override string Title => "插值数据无效";
}

/// <summary>
/// 上传的模板或 JSON 数据超过大小限制。
/// </summary>
public sealed class WordInterpolationTooLargeException : WordInterpolationException
{
    public WordInterpolationTooLargeException(string message)
        : base(message)
    {
    }

    public override string Code => "document.too_large";
    public override int StatusCode => StatusCodes.Status413PayloadTooLarge;
    public override string Title => "文件过大";
}

/// <summary>
/// 严格模式下缺少必填字段。
/// </summary>
public sealed class MissingInterpolationValuesException : WordInterpolationException
{
    public MissingInterpolationValuesException(IReadOnlyList<string> missingFields)
        : base($"以下字段缺少插值数据：{string.Join("、", missingFields)}")
    {
        MissingFields = missingFields;
    }

    public override string Code => "document.missing_values";
    public override int StatusCode => StatusCodes.Status422UnprocessableEntity;
    public override string Title => "缺少插值字段";

    /// <summary>
    /// 没有提供值的逻辑字段。
    /// </summary>
    public IReadOnlyList<string> MissingFields { get; }
}
