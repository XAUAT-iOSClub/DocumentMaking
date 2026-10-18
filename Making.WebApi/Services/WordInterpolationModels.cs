namespace Making.WebApi.Services;

/// <summary>
/// Word 文档插值结果。
/// </summary>
/// <param name="Content">生成后的 <c>.docx</c> 文件内容。</param>
/// <param name="FileName">建议的下载文件名。</param>
/// <param name="BookmarkCount">模板中的书签数量（去重后的书签名称数）。</param>
/// <param name="FieldCount">按 <c>TrimNumber</c> 规则合并后的逻辑字段数。</param>
/// <param name="ReplacedCount">实际替换的书签实例数。</param>
/// <param name="MissingFields">没有提供值的逻辑字段。</param>
public sealed record WordInterpolationResult(
    byte[] Content,
    string FileName,
    int BookmarkCount,
    int FieldCount,
    int ReplacedCount,
    IReadOnlyList<string> MissingFields);

/// <summary>
/// Word 模板书签信息。
/// </summary>
/// <param name="TrimNumber">是否忽略书签名称末尾的数字。</param>
/// <param name="BookmarkCount">模板中的书签数量（去重后的书签名称数）。</param>
/// <param name="FieldCount">按 <paramref name="TrimNumber"/> 规则合并后的逻辑字段数。</param>
/// <param name="Bookmarks">原始书签名称，保留模板中的出现顺序。</param>
/// <param name="Fields">逻辑字段名称，保留模板中的出现顺序。</param>
public sealed record WordTemplateInfo(
    bool TrimNumber,
    int BookmarkCount,
    int FieldCount,
    IReadOnlyList<string> Bookmarks,
    IReadOnlyList<string> Fields);
