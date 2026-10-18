using System.IO.Packaging;
using System.Xml.Linq;
using Jerky.Core;

namespace Jerky.Test;

public class JerkyEngineTests
{
    private string _tempDocxPath;

    [SetUp]
    public void Setup()
    {
        // 创建临时 DOCX 文件路径
        _tempDocxPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.docx");

        // 创建一个简单的 DOCX 文件，包含书签
        CreateTestDocxFile(_tempDocxPath);
    }

    [TearDown]
    public void TearDown()
    {
        // 删除临时文件
        if (File.Exists(_tempDocxPath))
        {
            File.Delete(_tempDocxPath);
        }
    }

    [Test]
    public void Constructor_ShouldInitializeJerkyEngine_WhenFilePathIsValid()
    {
        // Act
        var engine = new JerkyEngine(_tempDocxPath);

        // Assert
        Assert.That(engine, Is.Not.Null);
    }

    [Test]
    public async Task ReplaceBookmarksAsync_ShouldReplaceBookmarks_WhenBookmarksExist()
    {
        // Arrange
        var engine = new JerkyEngine(_tempDocxPath);
        var replacements = new Dictionary<string, object>
        {
            { "TestBookmark1", "ReplacedValue1" },
            { "TestBookmark2", "ReplacedValue2" }
        };

        // Act
        int replacedCount = await engine.ReplaceBookmarksAsync(replacements);

        // Assert
        Assert.That(replacedCount, Is.EqualTo(2));

        // 验证文档中确实包含替换后的值
        string docContent = ExtractDocumentContent(_tempDocxPath);
        Assert.That(docContent, Does.Contain("ReplacedValue1"));
        Assert.That(docContent, Does.Contain("ReplacedValue2"));
    }

    [Test]
    public async Task ReplaceBookmarksAsync_ShouldReturnZero_WhenNoBookmarksMatch()
    {
        // Arrange
        var engine = new JerkyEngine(_tempDocxPath);
        var replacements = new Dictionary<string, object>
        {
            { "NonExistentBookmark", "ReplacedValue" }
        };

        // Act
        int replacedCount = await engine.ReplaceBookmarksAsync(replacements);

        // Assert
        Assert.That(replacedCount, Is.EqualTo(0));
    }

    [Test]
    public async Task GetBookmarkNamesAsync_ShouldReturnAllBookmarkNames()
    {
        // Arrange
        var engine = new JerkyEngine(_tempDocxPath);

        // Act
        var names = await engine.GetBookmarkNamesAsync();

        // Assert
        Assert.That(
            names,
            Is.EquivalentTo(new[] { "TestBookmark1", "TestBookmark2", "TestBookmark11" }));
    }

    [Test]
    public void ReplaceBookmarksAsync_ShouldThrowArgumentNullException_WhenBookmarkReplacementsIsNull()
    {
        // Arrange
        var engine = new JerkyEngine(_tempDocxPath);

        // Act & Assert
        Assert.ThrowsAsync<ArgumentNullException>(async () =>
            await engine.ReplaceBookmarksAsync(null!));
    }

    [Test]
    public void ReplaceBookmarksAsync_ShouldThrowFileNotFoundException_WhenFileDoesNotExist()
    {
        // Arrange
        var nonExistentPath = Path.Combine(Path.GetTempPath(), "NonExistentFile.docx");
        var engine = new JerkyEngine(nonExistentPath);
        var replacements = new Dictionary<string, object>();

        // Act & Assert
        Assert.ThrowsAsync<FileNotFoundException>(async () =>
            await engine.ReplaceBookmarksAsync(replacements));
    }

    [Test]
    public async Task ReplaceBookmarksAsync_ShouldPreserveRunFormatting_WhenBookmarkHasFormattedRun()
    {
        // Arrange
        RecreateTestDocxFile("""
            <w:p>
              <w:bookmarkStart w:id="10" w:name="BoldBookmark"/>
              <w:r>
                <w:rPr><w:b/></w:rPr>
                <w:t>Original</w:t>
              </w:r>
              <w:bookmarkEnd w:id="10"/>
            </w:p>
            """);

        var engine = new JerkyEngine(_tempDocxPath);
        var replacements = new Dictionary<string, object>
        {
            ["BoldBookmark"] = "BoldValue"
        };

        // Act
        var replacedCount = await engine.ReplaceBookmarksAsync(replacements);

        // Assert
        Assert.That(replacedCount, Is.EqualTo(1));

        XNamespace w = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
        var document = XDocument.Parse(ExtractDocumentContent(_tempDocxPath));
        var replacedRun = document
            .Descendants(w + "r")
            .Single(run => run.Value == "BoldValue");

        Assert.That(replacedRun.Element(w + "rPr")?.Element(w + "b"), Is.Not.Null);
    }

    [Test]
    public async Task ReplaceBookmarksAsync_ShouldPreserveParagraphs_WhenBookmarkSpansMultipleParagraphs()
    {
        // Arrange
        RecreateTestDocxFile("""
            <w:p>
              <w:bookmarkStart w:id="10" w:name="MultiParagraph"/>
              <w:r><w:t>First</w:t></w:r>
            </w:p>
            <w:p>
              <w:r><w:t>Second</w:t></w:r>
              <w:bookmarkEnd w:id="10"/>
            </w:p>
            """);

        var engine = new JerkyEngine(_tempDocxPath);
        var replacements = new Dictionary<string, object>
        {
            ["MultiParagraph"] = "Replacement"
        };

        // Act
        var replacedCount = await engine.ReplaceBookmarksAsync(replacements);

        // Assert
        Assert.That(replacedCount, Is.EqualTo(1));

        XNamespace w = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
        var document = XDocument.Parse(ExtractDocumentContent(_tempDocxPath));
        var paragraphs = document.Descendants(w + "p").ToList();

        Assert.That(paragraphs, Has.Count.EqualTo(2));
        Assert.That(paragraphs[0].Value, Is.EqualTo("Replacement"));
        Assert.That(paragraphs[1].Value, Is.Empty);
        Assert.That(document.Descendants(w + "bookmarkEnd"), Has.Exactly(1).Items);
    }

    [Test]
    public async Task ReplaceBookmarksAsync_ShouldReplaceAllNumberedBookmarks_WhenTrimNumberIsTrue()
    {
        // Arrange
        RecreateTestDocxFile("""
            <w:p><w:bookmarkStart w:id="1" w:name="Item1"/><w:r><w:t>First</w:t></w:r><w:bookmarkEnd w:id="1"/></w:p>
            <w:p><w:bookmarkStart w:id="2" w:name="Item2"/><w:r><w:t>Second</w:t></w:r><w:bookmarkEnd w:id="2"/></w:p>
            <w:p><w:bookmarkStart w:id="3" w:name="Other"/><w:r><w:t>OtherValue</w:t></w:r><w:bookmarkEnd w:id="3"/></w:p>
            """);

        var engine = new JerkyEngine(_tempDocxPath)
        {
            TrimNumber = true
        };
        var replacements = new Dictionary<string, object>
        {
            ["Item"] = "Replaced"
        };

        // Act
        var replacedCount = await engine.ReplaceBookmarksAsync(replacements);

        // Assert
        Assert.That(replacedCount, Is.EqualTo(2));

        XNamespace w = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
        var paragraphs = XDocument
            .Parse(ExtractDocumentContent(_tempDocxPath))
            .Descendants(w + "p")
            .Select(paragraph => paragraph.Value)
            .ToList();

        Assert.That(paragraphs, Is.EqualTo(new[] { "Replaced", "Replaced", "OtherValue" }));
    }

    [Test]
    public async Task ReplaceBookmarksAsync_ShouldInsertValue_WhenBookmarkIsEmpty()
    {
        // Arrange
        RecreateTestDocxFile("""
            <w:p>
              <w:bookmarkStart w:id="5" w:name="EmptyBookmark"/>
              <w:bookmarkEnd w:id="5"/>
            </w:p>
            """);

        var engine = new JerkyEngine(_tempDocxPath);
        var replacements = new Dictionary<string, object>
        {
            ["EmptyBookmark"] = "Filled"
        };

        // Act
        var replacedCount = await engine.ReplaceBookmarksAsync(replacements);

        // Assert
        Assert.That(replacedCount, Is.EqualTo(1));

        XNamespace w = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
        var paragraph = XDocument
            .Parse(ExtractDocumentContent(_tempDocxPath))
            .Descendants(w + "p")
            .Single();

        Assert.That(paragraph.Value, Is.EqualTo("Filled"));
    }

    /// <summary>
    /// 创建一个简单的测试 DOCX 文件，包含书签
    /// </summary>
    private void CreateTestDocxFile(string filePath, string? documentXml = null)
    {
        using Package package = Package.Open(filePath, FileMode.Create);
        // 添加 [Content_Types].xml
        AddContentTypeFile(package);

        // 添加 _rels/.rels
        AddRelsFile(package);

        // 添加 word/_rels/document.xml.rels
        AddWordRelsFile(package);

        // 添加 word/document.xml，包含书签
        AddDocumentXmlFile(package, documentXml ?? CreateDefaultDocumentXml());

        // 添加 word/numbering.xml
        AddNumberingXmlFile(package);

        // 添加 word/styles.xml
        AddStylesXmlFile(package);

        // 添加 word/settings.xml
        AddSettingsXmlFile(package);

        // 添加 word/webSettings.xml
        AddWebSettingsXmlFile(package);

        // 添加 word/theme/theme1.xml
        AddThemeXmlFile(package);
    }

    /// <summary>
    /// 提取 DOCX 文件中的 document.xml 内容
    /// </summary>
    private static string ExtractDocumentContent(string filePath)
    {
        using Package package = Package.Open(filePath, FileMode.Open);
        PackagePart part = package.GetPart(new Uri("/word/document.xml", UriKind.Relative));
        using StreamReader reader = new StreamReader(part.GetStream());
        return reader.ReadToEnd();
    }

    /// <summary>
    /// 用自定义的 body 内容重建测试文档。
    /// </summary>
    private void RecreateTestDocxFile(string body)
    {
        if (File.Exists(_tempDocxPath))
        {
            File.Delete(_tempDocxPath);
        }

        CreateTestDocxFile(_tempDocxPath, CreateDocumentXml(body));
    }

    private static string CreateDocumentXml(string body)
    {
        return "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
               "<w:document xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\" " +
               "xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">" +
               "<w:body>" + body + "</w:body>" +
               "</w:document>";
    }

    private static string CreateDefaultDocumentXml()
    {
        return CreateDocumentXml(
            "<w:p>" +
            "  <w:bookmarkStart w:id=\"0\" w:name=\"TestBookmark1\"/>" +
            "  <w:r><w:t>OriginalValue1</w:t></w:r>" +
            "  <w:bookmarkEnd w:id=\"0\"/>" +
            "</w:p>" +
            "<w:p>" +
            "  <w:bookmarkStart w:id=\"1\" w:name=\"TestBookmark2\"/>" +
            "  <w:r><w:t>OriginalValue2</w:t></w:r>" +
            "  <w:bookmarkEnd w:id=\"1\"/>" +
            "</w:p>" +
            "<w:p>" +
            "  <w:bookmarkStart w:id=\"2\" w:name=\"TestBookmark11\"/>" +
            "  <w:r><w:t>OriginalValue11</w:t></w:r>" +
            "  <w:bookmarkEnd w:id=\"2\"/>" +
            "</w:p>" +
            "<w:p>" +
            "  <w:bookmarkStart w:id=\"99\" w:name=\"_GoBack\"/>" +
            "  <w:bookmarkEnd w:id=\"99\"/>" +
            "</w:p>");
    }

    #region Helper methods to create DOCX structure

    private void AddContentTypeFile(Package package)
    {
        Uri uri = new Uri("/[Content_Types].xml", UriKind.Relative);
        PackagePart part = package.CreatePart(uri, "application/vnd.openxmlformats-package.core-properties+xml");

        string content = "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                         "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
                         "  <Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
                         "  <Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
                         "  <Override PartName=\"/word/document.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml\"/>" +
                         "  <Override PartName=\"/word/numbering.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.numbering+xml\"/>" +
                         "  <Override PartName=\"/word/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.styles+xml\"/>" +
                         "  <Override PartName=\"/word/settings.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.settings+xml\"/>" +
                         "  <Override PartName=\"/word/webSettings.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.webSettings+xml\"/>" +
                         "  <Override PartName=\"/word/theme/theme1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.theme+xml\"/>" +
                         "</Types>";

        using StreamWriter writer = new StreamWriter(part.GetStream());
        writer.Write(content);
    }

    private void AddRelsFile(Package package)
    {
        Uri uri = new Uri("/_rels/.rels", UriKind.Relative);
        PackagePart part = package.CreatePart(uri, "application/vnd.openxmlformats-package.relationships+xml");

        string content = "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                         "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                         "  <Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"word/document.xml\"/>" +
                         "</Relationships>";

        using StreamWriter writer = new StreamWriter(part.GetStream());
        writer.Write(content);
    }

    private void AddWordRelsFile(Package package)
    {
        Uri uri = new Uri("/word/_rels/document.xml.rels", UriKind.Relative);
        PackagePart part = package.CreatePart(uri, "application/vnd.openxmlformats-package.relationships+xml");

        string content = "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                         "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                         "  <Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/numbering\" Target=\"numbering.xml\"/>" +
                         "  <Relationship Id=\"rId2\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/>" +
                         "  <Relationship Id=\"rId3\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/settings\" Target=\"settings.xml\"/>" +
                         "  <Relationship Id=\"rId4\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/webSettings\" Target=\"webSettings.xml\"/>" +
                         "  <Relationship Id=\"rId5\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/theme\" Target=\"theme/theme1.xml\"/>" +
                         "</Relationships>";

        using StreamWriter writer = new StreamWriter(part.GetStream());
        writer.Write(content);
    }

    private void AddDocumentXmlFile(Package package, string content)
    {
        Uri uri = new Uri("/word/document.xml", UriKind.Relative);
        PackagePart part = package.CreatePart(uri,
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml");

        using StreamWriter writer = new StreamWriter(part.GetStream());
        writer.Write(content);
    }

    private void AddNumberingXmlFile(Package package)
    {
        Uri uri = new Uri("/word/numbering.xml", UriKind.Relative);
        PackagePart part = package.CreatePart(uri,
            "application/vnd.openxmlformats-officedocument.wordprocessingml.numbering+xml");

        string content = "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                         "<w:numbering xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\"/>";

        using StreamWriter writer = new StreamWriter(part.GetStream());
        writer.Write(content);
    }

    private void AddStylesXmlFile(Package package)
    {
        Uri uri = new Uri("/word/styles.xml", UriKind.Relative);
        PackagePart part = package.CreatePart(uri,
            "application/vnd.openxmlformats-officedocument.wordprocessingml.styles+xml");

        string content = "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                         "<w:styles xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\"/>";

        using StreamWriter writer = new StreamWriter(part.GetStream());
        writer.Write(content);
    }

    private void AddSettingsXmlFile(Package package)
    {
        Uri uri = new Uri("/word/settings.xml", UriKind.Relative);
        PackagePart part = package.CreatePart(uri,
            "application/vnd.openxmlformats-officedocument.wordprocessingml.settings+xml");

        string content = "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                         "<w:settings xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\"/>";

        using StreamWriter writer = new StreamWriter(part.GetStream());
        writer.Write(content);
    }

    private void AddWebSettingsXmlFile(Package package)
    {
        Uri uri = new Uri("/word/webSettings.xml", UriKind.Relative);
        PackagePart part = package.CreatePart(uri,
            "application/vnd.openxmlformats-officedocument.wordprocessingml.webSettings+xml");

        string content = "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                         "<w:webSettings xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\"/>";

        using StreamWriter writer = new StreamWriter(part.GetStream());
        writer.Write(content);
    }

    private void AddThemeXmlFile(Package package)
    {
        Uri uri = new Uri("/word/theme/theme1.xml", UriKind.Relative);
        PackagePart part = package.CreatePart(uri, "application/vnd.openxmlformats-officedocument.theme+xml");

        string content = "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                         "<a:theme xmlns:a=\"http://schemas.openxmlformats.org/drawingml/2006/main\" name=\"Office Theme\">" +
                         "  <a:themeElements>" +
                         "    <a:clrScheme name=\"Office\"/>" +
                         "    <a:fontScheme name=\"Office\"/>" +
                         "    <a:fmtScheme name=\"Office\"/>" +
                         "  </a:themeElements>" +
                         "  <a:objectDefaults/>" +
                         "  <a:extraClrSchemeLst/>" +
                         "</a:theme>";

        using StreamWriter writer = new StreamWriter(part.GetStream());
        writer.Write(content);
    }

    #endregion
}