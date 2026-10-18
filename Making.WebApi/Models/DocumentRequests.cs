using Microsoft.AspNetCore.Mvc;

namespace Making.WebApi.Models;

/// <summary>
/// <c>POST /api/documents/interpolate</c> 的 multipart/form-data 请求。
/// </summary>
public sealed class InterpolateDocumentRequest
{
    /// <summary>
    /// <c>.docx</c> 模板文件。
    /// </summary>
    [FromForm(Name = "file")]
    public IFormFile? File { get; set; }

    /// <summary>
    /// JSON 对象字符串，属性名对应模板中的书签名称。
    /// </summary>
    [FromForm(Name = "data")]
    public string? Data { get; set; }

    /// <summary>
    /// 可选的 JSON 文件；与 <see cref="Data"/> 二选一。
    /// </summary>
    [FromForm(Name = "dataFile")]
    public IFormFile? DataFile { get; set; }

    /// <summary>
    /// 是否忽略书签名称末尾的数字，默认 <c>true</c>。
    /// </summary>
    [FromForm(Name = "trimNumber")]
    public bool? TrimNumber { get; set; }

    /// <summary>
    /// 为 <c>true</c> 时，模板中存在没有数据的字段就返回 422，不生成文件。
    /// </summary>
    [FromForm(Name = "strict")]
    public bool Strict { get; set; }
}

/// <summary>
/// <c>POST /api/documents/bookmarks</c> 的 multipart/form-data 请求。
/// </summary>
public sealed class InspectDocumentRequest
{
    /// <summary>
    /// <c>.docx</c> 模板文件。
    /// </summary>
    [FromForm(Name = "file")]
    public IFormFile? File { get; set; }

    /// <summary>
    /// 是否忽略书签名称末尾的数字，默认 <c>true</c>。
    /// </summary>
    [FromForm(Name = "trimNumber")]
    public bool? TrimNumber { get; set; }
}
