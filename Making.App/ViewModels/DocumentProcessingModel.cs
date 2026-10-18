using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Reactive;
using System.Reactive.Linq;
using System.Threading.Tasks;
using Jerky.Core;
using Jerky.Extension;
using Making.App.Models;
using ReactiveUI;

namespace Making.App.ViewModels;

public class DocumentProcessingModel : PageViewBase
{
    private string _documentPath = string.Empty;
    private string _status = "就绪";
    private bool _isProcessing;
    private bool _trimNumber = true;
    private BookmarkItem? _selectedBookmark;
    private string _newBookmarkName = string.Empty;
    private string _newBookmarkValue = string.Empty;

    public DocumentProcessingModel()
    {
        Title = "文档处理";
        Description = "选择 Word 模板，配置书签后批量替换。";
        Category = "文档";
        AddTag("Word");
        AddTag("书签");

        SelectDocumentCommand = ReactiveCommand.CreateFromTask(SelectDocumentAsync);
        LoadTemplateBookmarksCommand = ReactiveCommand.CreateFromTask(
            LoadTemplateBookmarksAsync,
            this.WhenAnyValue(x => x.DocumentPath)
                .Select(path => !string.IsNullOrWhiteSpace(path)));
        AddBookmarkCommand = ReactiveCommand.Create(
            AddBookmark,
            this.WhenAnyValue(x => x.NewBookmarkName, name => !string.IsNullOrWhiteSpace(name)));
        RemoveBookmarkCommand = ReactiveCommand.Create(
            RemoveBookmark,
            this.WhenAnyValue(x => x.SelectedBookmark)
                .Select(bookmark => bookmark is not null));
        ProcessDocumentCommand = ReactiveCommand.CreateFromTask(ProcessDocumentAsync);
    }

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

    /// <summary>
    /// 是否忽略书签末尾的数字，例如 Item1/Item2 都匹配 Item。
    /// </summary>
    public bool TrimNumber
    {
        get => _trimNumber;
        set => this.RaiseAndSetIfChanged(ref _trimNumber, value);
    }

    /// <summary>
    /// 当前配置的书签替换项。使用可观察集合以便界面实时刷新。
    /// </summary>
    public ObservableCollection<BookmarkItem> BookmarkItems { get; } = new();

    public BookmarkItem? SelectedBookmark
    {
        get => _selectedBookmark;
        set => this.RaiseAndSetIfChanged(ref _selectedBookmark, value);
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
    public ReactiveCommand<Unit, Unit> LoadTemplateBookmarksCommand { get; }
    public ReactiveCommand<Unit, Unit> AddBookmarkCommand { get; }
    public ReactiveCommand<Unit, Unit> RemoveBookmarkCommand { get; }
    public ReactiveCommand<Unit, Unit> ProcessDocumentCommand { get; }

    // 定义文件选择委托
    public delegate Task<string> FileSelectionDelegate();

    // 文件选择委托实例（由视图注入，避免 ViewModel 直接依赖 Avalonia）
    public FileSelectionDelegate? FileSelector { get; set; }

    private async Task SelectDocumentAsync()
    {
        Status = "选择文档...";

        if (FileSelector == null)
        {
            Status = "文件选择功能未实现";
            return;
        }

        var selectedPath = await FileSelector();

        if (!string.IsNullOrWhiteSpace(selectedPath))
        {
            DocumentPath = selectedPath;
            await LoadTemplateBookmarksAsync();
        }
        else
        {
            Status = "未选择文档";
        }
    }

    private async Task LoadTemplateBookmarksAsync()
    {
        if (string.IsNullOrWhiteSpace(DocumentPath) || !File.Exists(DocumentPath))
        {
            Status = "请先选择有效的模板文件";
            return;
        }

        try
        {
            var engine = new JerkyEngine(DocumentPath);
            var names = await engine.GetBookmarkNamesAsync();

            if (names.Count == 0)
            {
                BookmarkItems.Clear();
                SelectedBookmark = null;
                Status = "模板中没有书签";
                return;
            }

            // 重新加载时保留已经填写过的值。
            var existingValues = BookmarkItems
                .GroupBy(item => item.Name, StringComparer.Ordinal)
                .ToDictionary(
                    group => group.Key,
                    group => group.Last().Value,
                    StringComparer.Ordinal);

            var fields = TrimNumber
                ? names
                    .Select(name => name.RemoveTrailingDigits())
                    .Distinct(StringComparer.Ordinal)
                    .ToList()
                : names.ToList();

            BookmarkItems.Clear();
            SelectedBookmark = null;

            foreach (var field in fields)
            {
                existingValues.TryGetValue(field, out var value);
                BookmarkItems.Add(new BookmarkItem(field, value ?? string.Empty));
            }

            Status = TrimNumber
                ? $"已加载 {names.Count} 个书签，合并为 {fields.Count} 个字段"
                : $"已加载 {fields.Count} 个书签";
        }
        catch (Exception ex)
        {
            Status = $"读取模板书签失败：{ex.Message}";
        }
    }

    private void AddBookmark()
    {
        var name = NewBookmarkName.Trim();

        if (string.IsNullOrWhiteSpace(name))
        {
            Status = "书签名称不能为空";
            return;
        }

        var existing = BookmarkItems.FirstOrDefault(
            item => string.Equals(item.Name, name, StringComparison.Ordinal));

        if (existing != null)
        {
            var index = BookmarkItems.IndexOf(existing);
            var updated = new BookmarkItem(name, NewBookmarkValue);
            BookmarkItems[index] = updated;
            SelectedBookmark = updated;
            Status = $"已更新书签 {name}";
        }
        else
        {
            BookmarkItems.Add(new BookmarkItem(name, NewBookmarkValue));
            Status = $"已添加书签 {name}";
        }

        NewBookmarkName = string.Empty;
        NewBookmarkValue = string.Empty;
    }

    private void RemoveBookmark()
    {
        if (SelectedBookmark == null)
        {
            Status = "请先选择要删除的书签";
            return;
        }

        var name = SelectedBookmark.Name;
        BookmarkItems.Remove(SelectedBookmark);
        SelectedBookmark = null;
        Status = $"已删除书签 {name}";
    }

    private async Task ProcessDocumentAsync()
    {
        if (string.IsNullOrWhiteSpace(DocumentPath) || !File.Exists(DocumentPath))
        {
            Status = "错误：请选择有效的文档文件";
            return;
        }

        if (BookmarkItems.Count == 0)
        {
            Status = "错误：请添加至少一个书签";
            return;
        }

        try
        {
            IsProcessing = true;
            Status = "正在处理文档...";

            var replacements = BookmarkItems.ToDictionary(
                item => item.Name,
                item => (object)item.Value);

            var engine = new JerkyEngine(DocumentPath)
            {
                TrimNumber = TrimNumber
            };

            var result = await engine.ReplaceBookmarksAsync(replacements);

            Status = result == 0
                ? "处理完成，但没有匹配到任何书签"
                : $"处理完成，共替换 {result} 处书签";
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
