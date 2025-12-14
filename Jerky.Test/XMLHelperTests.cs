using System.Xml.Linq;
using Jerky.Helper;

namespace Jerky.Test;

// ReSharper disable once InconsistentNaming
public class XMLHelperTests
{
    private string _tempFilePath;

    [SetUp]
    public void Setup()
    {
        // 创建临时文件路径
        _tempFilePath = Path.GetTempFileName() + ".xml";

        // 创建测试 XML 内容
        string xmlContent =
            "<root><element1>value1</element1><element2>value2</element2><element1>value3</element1></root>";
        File.WriteAllText(_tempFilePath, xmlContent);
    }

    [TearDown]
    public void TearDown()
    {
        // 删除临时文件
        if (File.Exists(_tempFilePath))
        {
            File.Delete(_tempFilePath);
        }
    }

    [Test]
    public void LoadXml_ShouldLoadXmlDocument_WhenFilePathIsValid()
    {
        // Act
        XDocument document = XMLHelper.LoadXml(_tempFilePath);

        // Assert
        Assert.That(document, Is.Not.Null);
        Assert.That(document.Root, Is.Not.Null);
        Assert.That(document.Root.Name.LocalName, Is.EqualTo("root"));
    }

    [Test]
    public void SaveXml_ShouldSaveXmlDocument_WhenFilePathIsValid()
    {
        // Arrange
        var document = new XDocument(
            new XElement("testRoot",
                new XElement("testElement", "testValue")
            )
        );

        // Act
        XMLHelper.SaveXml(document, _tempFilePath);

        // Assert
        Assert.That(File.Exists(_tempFilePath), Is.True);

        var savedDocument = XDocument.Load(_tempFilePath);
        Assert.That(savedDocument.Root, Is.Not.Null);
        Assert.That(savedDocument.Root.Name.LocalName, Is.EqualTo("testRoot"));
    }

    [Test]
    public void FindElement_ShouldReturnFirstMatchingElement_WhenElementExists()
    {
        // Arrange
        var document = XMLHelper.LoadXml(_tempFilePath);

        // Act
        var element = XMLHelper.FindElement(document, "element1");

        // Assert
        Assert.That(element, Is.Not.Null);
        Assert.That(element.Value, Is.EqualTo("value1"));
    }

    [Test]
    public void FindElement_ShouldReturnNull_WhenElementDoesNotExist()
    {
        // Arrange
        var document = XMLHelper.LoadXml(_tempFilePath);

        // Act
        var element = XMLHelper.FindElement(document, "nonExistentElement");

        // Assert
        Assert.That(element, Is.Null);
    }

    [Test]
    public void FindElements_ShouldReturnAllMatchingElements_WhenElementsExist()
    {
        // Arrange
        var document = XMLHelper.LoadXml(_tempFilePath);

        // Act
        var elements = XMLHelper.FindElements(document, "element1");

        // Assert
        var xElements = elements as XElement[] ?? elements.ToArray();
        Assert.That(xElements, Is.Not.Null);
        Assert.That(xElements, Has.Length.EqualTo(2));
        Assert.That(xElements.Select(e => e.Value), Is.EquivalentTo(["value1", "value3"]));
    }

    [Test]
    public void FindElements_ShouldReturnEmptyCollection_WhenElementsDoNotExist()
    {
        // Arrange
        var document = XMLHelper.LoadXml(_tempFilePath);

        // Act
        var elements = XMLHelper.FindElements(document, "nonExistentElement");

        // Assert
        var xElements = elements as XElement[] ?? elements.ToArray();
        Assert.That(xElements, Is.Not.Null);
        Assert.That(xElements.Length, Is.EqualTo(0));
    }

    [Test]
    public void ReplaceElementContent_ShouldReplaceElementContent_WhenElementExists()
    {
        // Arrange
        var document = XMLHelper.LoadXml(_tempFilePath);
        var element = XMLHelper.FindElement(document, "element1");
        const string newContent = "newValue";

        // Act
        XMLHelper.ReplaceElementContent(element, newContent);

        // Assert
        Assert.That(element, Is.Not.Null);
        Assert.That(element.Value, Is.EqualTo(newContent));
    }

    [Test]
    public void ReplaceElementContent_ShouldDoNothing_WhenElementIsNull()
    {
        // Arrange
        XElement? element = null;
        const string newContent = "newValue";

        // Act & Assert
        // 验证调用不会引发异常
        Assert.DoesNotThrow(() => XMLHelper.ReplaceElementContent(element, newContent));
    }
}