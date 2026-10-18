namespace Jerky.Core;

///<summary>
///Jerky 引擎
///</summary>
///<remarks>用于替换 Word 文档中的书签内容。</remarks>
///<example>
///<code>
///var path = "path/to/your docx file";
///var engine = new JerkyEngine(path);
///
///var dict = new Dictionary&lt;string, object&gt;
///{
///    ["XAUAT"] = "西建大",
///    ["MIFANS"] = "米粉"
///};
///
///var replacedTags = await engine.ReplaceBookmarksAsync(dict);
///Console.WriteLine($"操作完成，共替换 {replacedTags} 处书签");
///</code>
///</example>
public class JerkyEngine
{
    private static readonly XNamespace W = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";

    private readonly string _path;

    ///<summary>
    ///是否去除书签名称末尾的数字
    ///</summary>
    ///<remarks>
    ///若模板中多个书签对应同一个值，可将此值设为 <c>true</c>，并在书签后加数字用于区分，
    ///替换时将忽略书签后的数字（例如 Item1、Item2 都匹配 Item）。
    ///</remarks>
    public bool TrimNumber { get; set; }

    ///<summary>
    ///构造方法
    ///</summary>
    ///<param name="path">文档路径</param>
    public JerkyEngine(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        _path = Path.GetFullPath(path);
    }

    /// <summary>
    /// 替换书签
    /// </summary>
    /// <param name="bookmarkReplacements">书签字典&lt;书签名称, 书签值&gt;</param>
    /// <returns>成功替换的书签数量</returns>
    /// <exception cref="ArgumentNullException">书签字典为 null</exception>
    /// <exception cref="FileNotFoundException">模板文件不存在</exception>
    public async Task<int> ReplaceBookmarksAsync(IDictionary<string, object> bookmarkReplacements)
    {
        ArgumentNullException.ThrowIfNull(bookmarkReplacements);

        if (!File.Exists(_path))
        {
            throw new FileNotFoundException("文件不存在", _path);
        }

        if (bookmarkReplacements.Count == 0)
        {
            return 0;
        }

        return await ReplaceBookmarksInnerAsync(bookmarkReplacements);
    }

    /// <summary>
    /// 读取模板中的书签名称
    /// </summary>
    /// <returns>去重后的书签名称列表（不包含 Word 内部的 _GoBack）</returns>
    /// <exception cref="FileNotFoundException">模板文件不存在</exception>
    public async Task<IReadOnlyList<string>> GetBookmarkNamesAsync()
    {
        if (!File.Exists(_path))
        {
            throw new FileNotFoundException("文件不存在", _path);
        }

        using var package = Package.Open(_path, FileMode.Open, FileAccess.Read);
        var documentPart = ZipHelper.GetPackagePart(package, "/word/document.xml");
        var documentContent = await ZipHelper.ReadPackagePartContentAsync(documentPart);
        var document = XDocument.Parse(documentContent);

        return document
            .Descendants(W + "bookmarkStart")
            .Select(start => start.Attribute(W + "name")?.Value)
            .Where(name => !string.IsNullOrWhiteSpace(name) &&
                           !string.Equals(name, "_GoBack", StringComparison.Ordinal))
            .Select(name => name!)
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }

    private async Task<int> ReplaceBookmarksInnerAsync(IDictionary<string, object> bookmarkReplacements)
    {
        // 临时文件放在目标目录中，这样写回时可以使用原子的 File.Move。
        var directory = Path.GetDirectoryName(_path) ?? Directory.GetCurrentDirectory();
        var tempFilePath = Path.Combine(
            directory,
            $".{Path.GetFileName(_path)}.{Guid.NewGuid():N}.tmp");

        try
        {
            File.Copy(_path, tempFilePath, true);

            int replacedCount;

            using (var package = ZipHelper.OpenPackage(tempFilePath, FileMode.Open))
            {
                var documentPart = ZipHelper.GetPackagePart(package, "/word/document.xml");
                var documentContent = await ZipHelper.ReadPackagePartContentAsync(documentPart);
                var document = XDocument.Parse(documentContent);

                replacedCount = ReplaceBookmarks(document, bookmarkReplacements);

                if (replacedCount > 0)
                {
                    await ZipHelper.WritePackagePartContentAsync(
                        documentPart,
                        document.ToString(SaveOptions.DisableFormatting));
                }
            }

            if (replacedCount > 0)
            {
                // 只有实际发生替换时才覆盖原文件，避免无意义的写入。
                File.Move(tempFilePath, _path, true);
            }

            return replacedCount;
        }
        finally
        {
            if (File.Exists(tempFilePath))
            {
                File.Delete(tempFilePath);
            }
        }
    }

    private int ReplaceBookmarks(XDocument document, IDictionary<string, object> bookmarkReplacements)
    {
        var replacedCount = 0;
        var replacedBookmarkIds = new HashSet<string>(StringComparer.Ordinal);

        foreach (var (bookmarkName, bookmarkValue) in bookmarkReplacements)
        {
            var replacementText = bookmarkValue?.ToString() ?? string.Empty;

            var bookmarkStarts = document
                .Descendants(W + "bookmarkStart")
                .Where(start => IsBookmarkMatch(start, bookmarkName))
                .ToList();

            foreach (var bookmarkStart in bookmarkStarts)
            {
                var bookmarkId = bookmarkStart.Attribute(W + "id")?.Value;

                // 同一个书签可能被多个键匹配（TrimNumber 场景），只替换一次。
                if (bookmarkId is null || !replacedBookmarkIds.Add(bookmarkId))
                {
                    continue;
                }

                var bookmarkEnd = FindBookmarkEnd(document, bookmarkId);

                if (bookmarkEnd is null)
                {
                    continue;
                }

                if (ReplaceBookmarkContent(document, bookmarkStart, bookmarkEnd, replacementText))
                {
                    replacedCount++;
                }
            }
        }

        return replacedCount;
    }

    private bool IsBookmarkMatch(XElement bookmarkStart, string bookmarkName)
    {
        var name = bookmarkStart.Attribute(W + "name")?.Value;

        if (name is null)
        {
            return false;
        }

        return TrimNumber
            ? string.Equals(name.RemoveTrailingDigits(), bookmarkName, StringComparison.Ordinal)
            : string.Equals(name, bookmarkName, StringComparison.Ordinal);
    }

    private static XElement? FindBookmarkEnd(XDocument document, string bookmarkId)
    {
        return document
            .Descendants(W + "bookmarkEnd")
            .FirstOrDefault(end => string.Equals(
                end.Attribute(W + "id")?.Value,
                bookmarkId,
                StringComparison.Ordinal));
    }

    ///<summary>
    ///将书签范围内的文本替换为指定内容。
    ///</summary>
    ///<remarks>
    ///只移除范围内的 run，并保留段落、表格、内容控件等结构，
    ///这样即使书签跨段落也不会删除整段内容。新 run 会继承第一个 run 的格式。
    ///</remarks>
    private static bool ReplaceBookmarkContent(
        XDocument document,
        XElement bookmarkStart,
        XElement bookmarkEnd,
        string replacementText)
    {
        if (!bookmarkStart.IsBefore(bookmarkEnd))
        {
            return false;
        }

        var runsInRange = document
            .DescendantNodes()
            .OfType<XElement>()
            .Where(element => element.Name == W + "r" &&
                              element.IsAfter(bookmarkStart) &&
                              element.IsBefore(bookmarkEnd))
            .ToList();

        var formatting = runsInRange
            .Select(run => run.Element(W + "rPr"))
            .FirstOrDefault(runProperties => runProperties is not null) is { } sourceFormatting
            ? new XElement(sourceFormatting)
            : null;

        foreach (var run in runsInRange)
        {
            run.Remove();
        }

        bookmarkStart.AddAfterSelf(CreateRun(replacementText, formatting));

        return true;
    }

    private static XElement CreateRun(string text, XElement? formatting)
    {
        var run = new XElement(W + "r");

        if (formatting is not null)
        {
            run.Add(formatting);
        }

        var lines = text
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n')
            .Split('\n');

        for (var i = 0; i < lines.Length; i++)
        {
            if (i > 0)
            {
                run.Add(new XElement(W + "br"));
            }

            run.Add(new XElement(
                W + "t",
                new XAttribute(XNamespace.Xml + "space", "preserve"),
                lines[i]));
        }

        return run;
    }
}
