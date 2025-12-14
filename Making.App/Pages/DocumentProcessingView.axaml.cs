using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using Making.App.ViewModels;

namespace Making.App.Pages;

public partial class DocumentProcessingView : UserControl
{
    public DocumentProcessingView()
    {
        InitializeComponent();
        
        // 订阅 DataContext 变化，以便在 ViewModel 可用时进行初始化
        DataContextChanged += OnDataContextChanged;
    }
    
    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (DataContext is DocumentProcessingModel viewModel)
        {
            // 设置文件选择委托
            viewModel.FileSelector = FileSelectionHandler;
        }
    }
    
    // 实现文件选择功能
    private async Task<string> FileSelectionHandler()
    {
        // 获取当前窗口
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel == null)
            return string.Empty;
        
        // 打开文件选择对话框
        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "选择文档文件",
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("Word 文档")
                {
                    Patterns = new[] { "*.docx" },
                    AppleUniformTypeIdentifiers = new[] { "org.openxmlformats.wordprocessingml.document" }
                }
            }
        });
        
        if (files.Count > 0)
        {
            var file = files[0];
            return file.Path.LocalPath;
        }
        
        return string.Empty;
    }
}