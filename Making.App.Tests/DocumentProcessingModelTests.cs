using System.Reactive.Linq;
using Making.App.ViewModels;

namespace Making.App.Tests;

[TestFixture]
public class DocumentProcessingModelTests
{
    private static string TemplatePath =>
        Path.Combine(AppContext.BaseDirectory, "Fixtures", "template.docx");

    private static string SampleValuesPath =>
        Path.Combine(AppContext.BaseDirectory, "Fixtures", "sample_values.json");

    [SetUp]
    public void RequireFixtures()
    {
        Assume.That(File.Exists(TemplatePath), Is.True, "缺少 doc-test 模板文件，跳过桌面端集成测试。");
        Assume.That(File.Exists(SampleValuesPath), Is.True, "缺少 sample_values.json，跳过桌面端集成测试。");
    }

    [Test]
    public async Task ProcessDocumentCommand_IsDisabledWithoutTemplateOrFields()
    {
        var model = new DocumentProcessingModel();

        Assert.That(await model.ProcessDocumentCommand.CanExecute.FirstAsync(), Is.False);

        model.NewFieldName = "CustomKey";
        model.NewFieldValue = "CustomValue";
        await model.AddFieldCommand.Execute().FirstAsync();

        // 有字段但没有模板路径，仍然不能处理。
        Assert.That(await model.ProcessDocumentCommand.CanExecute.FirstAsync(), Is.False);

        model.DocumentPath = TemplatePath;

        Assert.That(await model.ProcessDocumentCommand.CanExecute.FirstAsync(), Is.True);
    }

    [Test]
    public async Task ProcessDocumentCommand_RequiresFilledValueUnlessClearing()
    {
        var model = new DocumentProcessingModel
        {
            DocumentPath = TemplatePath
        };

        model.NewFieldName = "EmptyField";
        await model.AddFieldCommand.Execute().FirstAsync();

        Assert.That(await model.ProcessDocumentCommand.CanExecute.FirstAsync(), Is.False);

        model.SkipEmptyValues = false;

        Assert.That(await model.ProcessDocumentCommand.CanExecute.FirstAsync(), Is.True);
    }

    [Test]
    public async Task LoadTemplateBookmarks_WithTrimNumber_MergesNumericSuffixes()
    {
        var model = new DocumentProcessingModel();

        await LoadTemplateAsync(model);

        Assert.That(model.FieldCount, Is.EqualTo(54));
        Assert.That(model.TemplateFieldCount, Is.EqualTo(54));
        Assert.That(model.BookmarkItems.Select(item => item.Name), Does.Contain("ClubName"));
        Assert.That(model.BookmarkItems.Select(item => item.Name), Does.Not.Contain("ClubName2"));
        Assert.That(model.Status, Is.EqualTo("就绪"));
        Assert.That(model.IsBusy, Is.False);
    }

    [Test]
    public async Task LoadTemplateBookmarks_WithoutTrimNumber_KeepsRawBookmarks()
    {
        var model = new DocumentProcessingModel();

        await LoadTemplateAsync(model, trimNumber: false);

        Assert.That(model.FieldCount, Is.EqualTo(64));
        Assert.That(model.BookmarkItems.Select(item => item.Name), Does.Contain("ClubName2"));
    }

    [Test]
    public async Task ImportJson_FillsAllTemplateFields()
    {
        var model = new DocumentProcessingModel();
        await LoadTemplateAsync(model);
        model.JsonFileSelector = () => Task.FromResult<string?>(SampleValuesPath);

        await model.ImportJsonCommand.Execute().FirstAsync();

        Assert.That(model.FilledCount, Is.EqualTo(54));
        Assert.That(model.CustomFieldCount, Is.Zero);
        Assert.That(model.Status, Is.EqualTo("已导入"));
        Assert.That(
            model.BookmarkItems.Single(item => item.Name == "ClubName").Value,
            Is.EqualTo("西建大开源硬件社"));
    }

    [Test]
    public async Task ImportJson_MapsNumericSuffixToTrimmedField()
    {
        var model = new DocumentProcessingModel();
        await LoadTemplateAsync(model);

        var path = Path.GetTempFileName();

        try
        {
            await File.WriteAllTextAsync(path, """{"ClubName2":"映射后的社团名称"}""");
            model.JsonFileSelector = () => Task.FromResult<string?>(path);

            await model.ImportJsonCommand.Execute().FirstAsync();

            Assert.That(
                model.BookmarkItems.Single(item => item.Name == "ClubName").Value,
                Is.EqualTo("映射后的社团名称"));
            Assert.That(model.CustomFieldCount, Is.Zero);
            Assert.That(model.Status, Is.EqualTo("已导入"));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Test]
    public async Task SearchText_FiltersFieldsByName()
    {
        var model = new DocumentProcessingModel();
        await LoadTemplateAsync(model);

        model.SearchText = "participant";

        Assert.That(model.FilteredFields, Has.Count.EqualTo(27));
        Assert.That(model.HasNoVisibleFields, Is.False);

        model.SearchText = "不存在的字段";

        Assert.That(model.FilteredFields, Is.Empty);
        Assert.That(model.HasNoVisibleFields, Is.True);

        model.SearchText = string.Empty;

        Assert.That(model.FilteredFields, Has.Count.EqualTo(54));
    }

    [Test]
    public async Task AddField_AddsCustomFieldAndRemoveField_RemovesIt()
    {
        var model = new DocumentProcessingModel();
        await LoadTemplateAsync(model);

        model.NewFieldName = "CustomKey";
        model.NewFieldValue = "CustomValue";
        await model.AddFieldCommand.Execute().FirstAsync();

        Assert.That(model.FieldCount, Is.EqualTo(55));
        Assert.That(model.CustomFieldCount, Is.EqualTo(1));
        Assert.That(model.BookmarkItems.Single(item => item.Name == "CustomKey").IsTemplateField, Is.False);

        var custom = model.BookmarkItems.Single(item => item.Name == "CustomKey");
        model.RemoveField(custom);

        Assert.That(model.FieldCount, Is.EqualTo(54));
        Assert.That(model.CustomFieldCount, Is.Zero);
    }

    [Test]
    public async Task ReloadTemplate_PreservesCustomFieldsAndFilledValues()
    {
        var model = new DocumentProcessingModel();
        await LoadTemplateAsync(model);

        model.NewFieldName = "CustomKey";
        model.NewFieldValue = "CustomValue";
        await model.AddFieldCommand.Execute().FirstAsync();

        var clubName = model.BookmarkItems.Single(item => item.Name == "ClubName");
        clubName.Value = "保留的值";

        await model.LoadTemplateBookmarksCommand.Execute().FirstAsync();

        Assert.That(model.FieldCount, Is.EqualTo(55));
        Assert.That(model.CustomFieldCount, Is.EqualTo(1));
        Assert.That(model.BookmarkItems.Single(item => item.Name == "CustomKey").Value,
            Is.EqualTo("CustomValue"));
        Assert.That(model.BookmarkItems.Single(item => item.Name == "ClubName").Value,
            Is.EqualTo("保留的值"));
    }

    [Test]
    public async Task ProcessDocument_WithImportedValues_WritesBackTemplate()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.docx");
        File.Copy(TemplatePath, path);

        try
        {
            var model = new DocumentProcessingModel
            {
                DocumentPath = path
            };
            await model.LoadTemplateBookmarksCommand.Execute().FirstAsync();

            model.JsonFileSelector = () => Task.FromResult<string?>(SampleValuesPath);
            await model.ImportJsonCommand.Execute().FirstAsync();

            await model.ProcessDocumentCommand.Execute().FirstAsync();

            Assert.That(model.Status, Does.StartWith("已替换"));
            Assert.That(new FileInfo(path).Length, Is.GreaterThan(0));
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static async Task LoadTemplateAsync(DocumentProcessingModel model, bool trimNumber = true)
    {
        model.TrimNumber = trimNumber;
        model.DocumentPath = TemplatePath;
        await model.LoadTemplateBookmarksCommand.Execute().FirstAsync();
    }
}
