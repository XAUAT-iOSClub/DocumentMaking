using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reactive;
using System.Threading.Tasks;
using Jerky.Core;
using ReactiveUI;
using SukiUI.Dialogs;

namespace Making.App.ViewModels;

public class DocumentProcessingModel : PageViewBase
{
    private string _documentPath = string.Empty;
    private string _status = "就绪";
    private bool _isProcessing = false;
    private Dictionary<string, string> _bookmarkDictionary = new();
    private string _newBookmarkName = string.Empty;
    private string _newBookmarkValue = string.Empty;

    public string DocumentPath
    {
        get => _documentPath;
        set => this.RaiseAndSetIfChanged(ref _documentPath, value);
    }

    public string Status
    {
        get => _status;
        set => this.RaiseAndSetIfChanged(ref _status, value);
    }

    public bool IsProcessing
    {
        get => _isProcessing;
        set => this.RaiseAndSetIfChanged(ref _isProcessing, value);
    }

    public Dictionary<string, string> BookmarkDictionary
    {
        get => _bookmarkDictionary;
        set => this.RaiseAndSetIfChanged(ref _bookmarkDictionary, value);
    }

    public string NewBookmarkName
    {
        get => _newBookmarkName;
        set => this.RaiseAndSetIfChanged(ref _newBookmarkName, value);
    }

    public string NewBookmarkValue
    {
        get => _newBookmarkValue;
        set => this.RaiseAndSetIfChanged(ref _newBookmarkValue, value);
    }

    public ReactiveCommand<Unit, Unit> SelectDocumentCommand { get; }
    public ReactiveCommand<Unit, Unit> AddBookmarkCommand { get; }
    public ReactiveCommand<Unit, Unit> RemoveBookmarkCommand { get; }
    public ReactiveCommand<Unit, Unit> ProcessDocumentCommand { get; }

    private readonly ISukiDialogManager _dialogManager;
    
    public DocumentProcessingModel(ISukiDialogManager dialogManager)
    {
        _dialogManager = dialogManager;
        
        // 初始化标题
        Title = "文档处理";
        
        // 初始化命令
        SelectDocumentCommand = ReactiveCommand.CreateFromTask(SelectDocumentAsync);
        AddBookmarkCommand = ReactiveCommand.Create(AddBookmark);
        RemoveBookmarkCommand = ReactiveCommand.CreateFromTask(RemoveBookmarkAsync);
        ProcessDocumentCommand = ReactiveCommand.CreateFromTask(ProcessDocumentAsync);
    }
    
    // 构造函数重载，用于设计时数据
    public DocumentProcessingModel()
        : this(new SukiDialogManager())
    {
        // 初始化标题
        Title = "文档处理";
    }
    
    // 定义文件选择委托
    public delegate Task<string> FileSelectionDelegate();
    
    // 文件选择委托实例
    public FileSelectionDelegate? FileSelector { get; set; }
    
    private async Task SelectDocumentAsync()
    {
        Status = "选择文档...";
        
        if (FileSelector != null)
        {
            var selectedPath = await FileSelector();
            if (!string.IsNullOrWhiteSpace(selectedPath))
            {
                DocumentPath = selectedPath;
                Status = "文档已选择";
            }
            else
            {
                Status = "未选择文档";
            }
        }
        else
        {
            Status = "文件选择功能未实现";
        }
    }
    
    private void AddBookmark()
    {
        if (!string.IsNullOrWhiteSpace(NewBookmarkName))
        {
            BookmarkDictionary[NewBookmarkName] = NewBookmarkValue;
            NewBookmarkName = string.Empty;
            NewBookmarkValue = string.Empty;
        }
    }
    
    private async Task RemoveBookmarkAsync()
    {
        // 这里需要实现书签删除逻辑，可能需要对话框确认
    }
    
    private async Task ProcessDocumentAsync()
    {
        if (string.IsNullOrWhiteSpace(DocumentPath) || !File.Exists(DocumentPath))
        {
            Status = "错误：请选择有效的文档文件";
            return;
        }
        
        if (BookmarkDictionary.Count == 0)
        {
            Status = "错误：请添加至少一个书签";
            return;
        }
        
        try
        {
            IsProcessing = true;
            Status = "正在处理文档...";
            
            var engine = new JerkyEngine(DocumentPath);
            var result = await engine.ReplaceBookmarksAsync(BookmarkDictionary.ToDictionary(kvp => kvp.Key, kvp => (object)kvp.Value));
            
            Status = $"处理完成，共替换 {result} 处书签";
        }
        catch (Exception ex)
        {
            Status = $"处理失败：{ex.Message}";
        }
        finally
        {
            IsProcessing = false;
        }
    }
}