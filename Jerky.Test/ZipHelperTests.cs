using System.IO.Packaging;
using Jerky.Helper;

namespace Jerky.Test;

public class ZipHelperTests
{
    private string _tempFilePath;

    [SetUp]
    public void Setup()
    {
        // 创建临时 ZIP 文件路径
        _tempFilePath = Path.GetTempFileName() + ".zip";

        // 创建一个简单的 ZIP 包用于测试
        using Package package = Package.Open(_tempFilePath, FileMode.Create);
        // 添加一个测试部件
        Uri partUri = new Uri("/test/part1.txt", UriKind.Relative);
        PackagePart part = package.CreatePart(partUri, "text/plain");

        using StreamWriter writer = new StreamWriter(part.GetStream());
        writer.Write("Test content");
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
    public void OpenPackage_ShouldOpenPackage_WhenFilePathIsValid()
    {
        // Act
        using Package package = ZipHelper.OpenPackage(_tempFilePath, FileMode.Open);
        // Assert
        Assert.That(package, Is.Not.Null);
    }

    [Test]
    public void GetPackagePart_ShouldReturnPackagePart_WhenPartExists()
    {
        // Arrange
        using Package package = ZipHelper.OpenPackage(_tempFilePath, FileMode.Open);
        // Act
        PackagePart part = ZipHelper.GetPackagePart(package, "/test/part1.txt");

        // Assert
        Assert.That(part, Is.Not.Null);
        Assert.That(part.Uri.ToString(), Is.EqualTo("/test/part1.txt"));
    }

    [Test]
    public void ReadPackagePartContent_ShouldReturnContent_WhenPartExists()
    {
        // Arrange
        using Package package = ZipHelper.OpenPackage(_tempFilePath, FileMode.Open);
        PackagePart part = ZipHelper.GetPackagePart(package, "/test/part1.txt");

        // Act
        string content = ZipHelper.ReadPackagePartContent(part);

        // Assert
        Assert.That(content, Is.EqualTo("Test content"));
    }

    [Test]
    public void WritePackagePartContent_ShouldWriteContent_WhenPartExists()
    {
        // Arrange
        string newContent = "New test content";

        using Package package = ZipHelper.OpenPackage(_tempFilePath, FileMode.Open);
        PackagePart part = ZipHelper.GetPackagePart(package, "/test/part1.txt");

        // Act
        ZipHelper.WritePackagePartContent(part, newContent);

        // Assert
        string readContent = ZipHelper.ReadPackagePartContent(part);
        Assert.That(readContent, Is.EqualTo(newContent));
    }

    [Test]
    public async Task ReadPackagePartContentAsync_ShouldReturnContent_WhenPartExists()
    {
        // Arrange
        using Package package = ZipHelper.OpenPackage(_tempFilePath, FileMode.Open);
        PackagePart part = ZipHelper.GetPackagePart(package, "/test/part1.txt");

        // Act
        string content = await ZipHelper.ReadPackagePartContentAsync(part);

        // Assert
        Assert.That(content, Is.EqualTo("Test content"));
    }

    [Test]
    public async Task WritePackagePartContentAsync_ShouldWriteContent_WhenPartExists()
    {
        // Arrange
        string newContent = "New async test content";

        using Package package = ZipHelper.OpenPackage(_tempFilePath, FileMode.Open);
        PackagePart part = ZipHelper.GetPackagePart(package, "/test/part1.txt");

        // Act
        await ZipHelper.WritePackagePartContentAsync(part, newContent);

        // Assert
        string readContent = await ZipHelper.ReadPackagePartContentAsync(part);
        Assert.That(readContent, Is.EqualTo(newContent));
    }

    [Test]
    public void ClosePackage_ShouldClosePackage_WhenPackageIsOpen()
    {
        // Arrange
        Package package = ZipHelper.OpenPackage(_tempFilePath, FileMode.Open);

        // Act & Assert
        // 验证调用不会引发异常
        Assert.DoesNotThrow(() => ZipHelper.ClosePackage(package));
    }
}