namespace Making.WebApi.Services;

/// <summary>
/// 使用 JSON 数据填充 Word 模板书签的服务。
/// </summary>
public interface IWordInterpolationService
{
    /// <summary>
    /// 将 JSON 数据写入模板中的同名书签，并返回生成后的完整 <c>.docx</c> 文件。
    /// </summary>
    /// <param name="templateContent">模板文件内容。</param>
    /// <param name="templateFileName">模板文件名，用于校验扩展名和生成下载文件名。</param>
    /// <param name="templateLength">模板文件长度，用于提前校验大小。</param>
    /// <param name="jsonData">JSON 对象字符串，属性名对应书签名称。</param>
    /// <param name="trimNumber">是否忽略书签名称末尾的数字，例如用 <c>Item</c> 匹配 <c>Item1</c>、<c>Item2</c>。</param>
    /// <param name="strict">为 <c>true</c> 时，只要模板中有字段缺少数据就返回错误，不生成文件。</param>
    /// <param name="cancellationToken">取消标记。</param>
    /// <returns>生成后的文档内容和替换统计。</returns>
    /// <exception cref="UnsupportedWordTemplateException">文件不是 <c>.docx</c>。</exception>
    /// <exception cref="InvalidWordTemplateException">文件不是有效的 Word 文档。</exception>
    /// <exception cref="InvalidInterpolationDataException">JSON 数据无效。</exception>
    /// <exception cref="WordInterpolationTooLargeException">文件超过大小限制。</exception>
    /// <exception cref="MissingInterpolationValuesException">严格模式下存在缺少值的字段。</exception>
    Task<WordInterpolationResult> InterpolateAsync(
        Stream templateContent,
        string templateFileName,
        long templateLength,
        string jsonData,
        bool trimNumber = true,
        bool strict = false,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 读取模板中的书签和逻辑字段名称，供调用方准备 JSON 数据。
    /// </summary>
    /// <param name="templateContent">模板文件内容。</param>
    /// <param name="templateFileName">模板文件名。</param>
    /// <param name="templateLength">模板文件长度。</param>
    /// <param name="trimNumber">是否忽略书签名称末尾的数字。</param>
    /// <param name="cancellationToken">取消标记。</param>
    /// <returns>模板书签信息。</returns>
    Task<WordTemplateInfo> InspectAsync(
        Stream templateContent,
        string templateFileName,
        long templateLength,
        bool trimNumber = true,
        CancellationToken cancellationToken = default);
}
