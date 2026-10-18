using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Making.App.Models;
using Making.App.ViewModels;

namespace Making.App.Pages;

public partial class DocumentProcessingView : UserControl
{
    private static readonly FilePickerFileType WordFileType = new("Word 文档")
    {
        Patterns = new[] { "*.docx" },
        AppleUniformTypeIdentifiers = new[] { "org.openxmlformats.wordprocessingml.document" },
        MimeTypes = new[] { "application/vnd.openxmlformats-officedocument.wordprocessingml.document" }
    };

    private static readonly FilePickerFileType JsonFileType = new("JSON 文件")
    {
        Patterns = new[] { "*.json" },
        AppleUniformTypeIdentifiers = new[] { "public.json" },
        MimeTypes = new[] { "application/json" }
    };

    public DocumentProcessingView()
    {
        InitializeComponent();

        // 订阅 DataContext 变化，以便在 ViewModel 可用时注入文件选择器。
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (DataContext is DocumentProcessingModel viewModel)
        {
            viewModel.FileSelector = FileSelectionHandler;
            viewModel.JsonFileSelector = JsonFileSelectionHandler;
            viewModel.JsonFileSaver = JsonFileSaveHandler;
        }
    }

    private void RemoveFieldButton_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: BookmarkItem item } &&
            DataContext is DocumentProcessingModel viewModel)
        {
            viewModel.RemoveField(item);
        }
    }

    // 选择 Word 模板文件。
    private async Task<string> FileSelectionHandler()
    {
        var topLevel = TopLevel.GetTopLevel(this);

        if (topLevel == null)
        {
            return string.Empty;
        }

        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "选择 Word 模板",
            AllowMultiple = false,
            FileTypeFilter = new[] { WordFileType }
        });

        return files.Count > 0 ? files[0].Path.LocalPath : string.Empty;
    }

    // 选择要导入的 KV JSON 文件。
    private async Task<string?> JsonFileSelectionHandler()
    {
        var topLevel = TopLevel.GetTopLevel(this);

        if (topLevel == null)
        {
            return null;
        }

        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "导入 KV JSON",
            AllowMultiple = false,
            FileTypeFilter = new[] { JsonFileType }
        });

        return files.Count > 0 ? files[0].Path.LocalPath : null;
    }

    // 选择 KV JSON 的保存位置。
    private async Task<string?> JsonFileSaveHandler(string suggestedFileName)
    {
        var topLevel = TopLevel.GetTopLevel(this);

        if (topLevel == null)
        {
            return null;
        }

        var file = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "导出 KV JSON",
            SuggestedFileName = suggestedFileName,
            DefaultExtension = "json",
            FileTypeChoices = new[] { JsonFileType }
        });

        return file?.Path.LocalPath;
    }
}
