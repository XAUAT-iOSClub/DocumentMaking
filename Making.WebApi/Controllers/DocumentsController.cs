using System.Globalization;
using System.Text;
using Making.WebApi.Models;
using Making.WebApi.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Making.WebApi.Controllers;

/// <summary>
/// Word 文档书签插值接口。
/// </summary>
[ApiController]
[Route("api/documents")]
public sealed class DocumentsController : ControllerBase
{
    private const string DocxContentType =
        "application/vnd.openxmlformats-officedocument.wordprocessingml.document";

    private const long MaxRequestBytes = 32L * 1024 * 1024;
    private const int MaxInlineDataLength = 2 * 1024 * 1024;

    private readonly IWordInterpolationService _interpolationService;
    private readonly WordInterpolationOptions _options;
    private readonly ILogger<DocumentsController> _logger;

    public DocumentsController(
        IWordInterpolationService interpolationService,
        IOptions<WordInterpolationOptions> options,
        ILogger<DocumentsController> logger)
    {
        ArgumentNullException.ThrowIfNull(interpolationService);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);

        _interpolationService = interpolationService;
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>
    /// 使用 JSON 数据填充 Word 模板中的书签，返回生成后的完整 <c>.docx</c> 文件。
    /// </summary>
    /// <remarks>
    /// 请求必须使用 <c>multipart/form-data</c>：
    /// <list type="bullet">
    /// <item><description><c>file</c>：模板文件（必填，仅支持 <c>.docx</c>）。</description></item>
    /// <item><description><c>data</c>：JSON 对象字符串（与 <c>dataFile</c> 二选一）。</description></item>
    /// <item><description><c>dataFile</c>：JSON 文件（与 <c>data</c> 二选一）。</description></item>
    /// <item><description><c>trimNumber</c>：是否忽略书签末尾数字，默认 <c>true</c>。</description></item>
    /// <item><description><c>strict</c>：缺少字段时是否返回 422，默认 <c>false</c>。</description></item>
    /// </list>
    /// 响应头包含 <c>X-Bookmark-Count</c>、<c>X-Field-Count</c>、<c>X-Replaced-Count</c>
    /// 和 <c>X-Missing-Field-Count</c> 统计信息。
    /// </remarks>
    [HttpPost("interpolate")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxRequestBytes)]
    [RequestFormLimits(
        MultipartBodyLengthLimit = MaxRequestBytes,
        ValueLengthLimit = MaxInlineDataLength)]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK, DocxContentType)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status413PayloadTooLarge, "application/problem+json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status415UnsupportedMediaType, "application/problem+json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity, "application/problem+json")]
    public async Task<IActionResult> InterpolateAsync(
        [FromForm] InterpolateDocumentRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            if (request.File is null)
            {
                throw new InvalidWordTemplateException("请通过 file 字段上传 .docx 模板文件。");
            }

            // 兼容 curl -F "data=@values.json" 这类把 JSON 作为文件上传的客户端。
            if (request.DataFile is null &&
                Request.HasFormContentType &&
                Request.Form.Files.GetFile("data") is { } inlineDataFile)
            {
                request.DataFile = inlineDataFile;
            }

            var jsonData = await ReadDataJsonAsync(request, cancellationToken);

            await using var templateStream = request.File.OpenReadStream();

            var result = await _interpolationService.InterpolateAsync(
                templateStream,
                request.File.FileName,
                request.File.Length,
                jsonData,
                request.TrimNumber ?? true,
                request.Strict,
                cancellationToken);

            Response.Headers["X-Bookmark-Count"] =
                result.BookmarkCount.ToString(CultureInfo.InvariantCulture);
            Response.Headers["X-Field-Count"] =
                result.FieldCount.ToString(CultureInfo.InvariantCulture);
            Response.Headers["X-Replaced-Count"] =
                result.ReplacedCount.ToString(CultureInfo.InvariantCulture);
            Response.Headers["X-Missing-Field-Count"] =
                result.MissingFields.Count.ToString(CultureInfo.InvariantCulture);

            return File(result.Content, DocxContentType, result.FileName);
        }
        catch (WordInterpolationException exception)
        {
            return ToProblem(exception);
        }
    }

    /// <summary>
    /// 读取 Word 模板中的书签和逻辑字段名称，用于准备 JSON 数据。
    /// </summary>
    /// <remarks>
    /// 请求使用 <c>multipart/form-data</c>，<c>file</c> 为模板文件，
    /// <c>trimNumber</c> 控制是否合并带数字后缀的书签（默认 <c>true</c>）。
    /// </remarks>
    [HttpPost("bookmarks")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
    [ProducesResponseType(typeof(WordTemplateInfo), StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status413PayloadTooLarge, "application/problem+json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status415UnsupportedMediaType, "application/problem+json")]
    public async Task<IActionResult> GetBookmarksAsync(
        [FromForm] InspectDocumentRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            if (request.File is null)
            {
                throw new InvalidWordTemplateException("请通过 file 字段上传 .docx 模板文件。");
            }

            await using var templateStream = request.File.OpenReadStream();

            var result = await _interpolationService.InspectAsync(
                templateStream,
                request.File.FileName,
                request.File.Length,
                request.TrimNumber ?? true,
                cancellationToken);

            return Ok(result);
        }
        catch (WordInterpolationException exception)
        {
            return ToProblem(exception);
        }
    }

    private async Task<string> ReadDataJsonAsync(
        InterpolateDocumentRequest request,
        CancellationToken cancellationToken)
    {
        var hasInlineData = !string.IsNullOrWhiteSpace(request.Data);
        var dataFile = request.DataFile;

        if (hasInlineData && dataFile is { Length: > 0 })
        {
            throw new InvalidInterpolationDataException(
                "data 与 dataFile 只能提供一个。");
        }

        if (dataFile is { Length: > 0 })
        {
            if (dataFile.Length > _options.MaxJsonLength)
            {
                throw new WordInterpolationTooLargeException(
                    $"JSON 数据不能超过 {_options.MaxJsonLength:N0} 字节。");
            }

            using var reader = new StreamReader(
                dataFile.OpenReadStream(),
                Encoding.UTF8,
                detectEncodingFromByteOrderMarks: true);

            return await reader.ReadToEndAsync(cancellationToken);
        }

        return request.Data ?? string.Empty;
    }

    private IActionResult ToProblem(WordInterpolationException exception)
    {
        _logger.LogWarning(
            "Word 文档请求失败：{Code} - {Message}",
            exception.Code,
            exception.Message);

        var extensions = new Dictionary<string, object?>
        {
            ["code"] = exception.Code
        };

        if (exception is MissingInterpolationValuesException missingValues)
        {
            extensions["missingFields"] = missingValues.MissingFields;
        }

        return Problem(
            statusCode: exception.StatusCode,
            title: exception.Title,
            detail: exception.Message,
            extensions: extensions);
    }
}
