namespace Making.WebApi.Services;

/// <summary>
/// Word 文档插值服务的配置项。
/// </summary>
public sealed class WordInterpolationOptions
{
    /// <summary>
    /// 配置节名称。
    /// </summary>
    public const string SectionName = "WordInterpolation";

    /// <summary>
    /// 允许上传的模板文件大小上限，默认 25 MiB。
    /// </summary>
    public long MaxTemplateSizeBytes { get; set; } = 25 * 1024 * 1024;

    /// <summary>
    /// 允许传入的 JSON 数据长度上限，默认 1 MiB。
    /// </summary>
    public int MaxJsonLength { get; set; } = 1024 * 1024;
}
