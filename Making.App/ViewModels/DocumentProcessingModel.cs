using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Reactive;
using System.Reactive.Linq;
using System.Threading.Tasks;
using Jerky.Core;
using Jerky.Extension;
using Making.App.Models;
using Making.App.Services;
using ReactiveUI;

namespace Making.App.ViewModels;

public class DocumentProcessingModel : PageViewBase
{
    private const long MaxJsonFileBytes = 2 * 1024 * 1024;

    private string _documentPath = string.Empty;
    private string _status = "就绪";
    private bool _isProcessing;
    private bool _isLoading;
    private bool _reloadRequested;
    private bool _trimNumber = true;
    private bool _skipEmptyValues = true;
    private string _searchText = string.Empty;
    private string _newFieldName = string.Empty;
    private string _newFieldValue = string.Empty;

    public DocumentProcessingModel()
    {
        Title = "生成";
        Description = "模板 → 字段 → 文档";
        Category = "文档";
        AddTag("Word");
        AddTag("KV");
        AddTag("表单");

        SelectDocumentCommand = ReactiveCommand.CreateFromTask(
            SelectDocumentAsync,
            CanRunWhenIdle());
        LoadTemplateBookmarksCommand = ReactiveCommand.CreateFromTask(
            LoadTemplateBookmarksAsync,
            this.WhenAnyValue(
                x => x.DocumentPath,
                x => x.IsProcessing,
                x => x.IsLoading,
                (path, processing, loading) =>
                    !processing && !loading && !string.IsNullOrWhiteSpace(path)));
        AddFieldCommand = ReactiveCommand.Create(
            AddField,
            this.WhenAnyValue(
                x => x.NewFieldName,
                x => x.IsProcessing,
                x => x.IsLoading,
                (name, processing, loading) =>
                    !processing && !loading && !string.IsNullOrWhiteSpace(name)));
        ImportJsonCommand = ReactiveCommand.CreateFromTask(
            ImportJsonAsync,
            CanRunWhenIdle());
        ExportJsonCommand = ReactiveCommand.CreateFromTask(
            ExportJsonAsync,
            CanRunWhenIdle());
        ProcessDocumentCommand = ReactiveCommand.CreateFromTask(
            ProcessDocumentAsync,
            this.WhenAnyValue(
                x => x.DocumentPath,
                x => x.HasFields,
                x => x.HasProcessableValues,
                x => x.IsProcessing,
                x => x.IsLoading,
                (path, hasFields, hasValues, processing, loading) =>
                    !processing &&
                    !loading &&
                    hasFields &&
                    hasValues &&
                    !string.IsNullOrWhiteSpace(path)));    }

    /// <summary>
    /// 模板文件名，未选择时显示占位文案。
    /// </summary>
    public string DocumentFileName =>
        string.IsNullOrWhiteSpace(DocumentPath)
            ? "未选择模板"
            : Path.GetFileName(DocumentPath);

    public string DocumentPath
    {
        get => _documentPath;
        set
        {
            if (string.Equals(_documentPath, value, StringComparison.Ordinal))
            {
                return;
            }

            this.RaiseAndSetIfChanged(ref _documentPath, value);
            this.RaisePropertyChanged(nameof(DocumentFileName));
        }
    }

    public string Status
    {
        get => _status;
        private set
        {
            if (string.Equals(_status, value, StringComparison.Ordinal))
            {
                return;
            }

            this.RaiseAndSetIfChanged(ref _status, value);
            this.RaisePropertyChanged(nameof(HasError));
        }
    }

    public bool HasError =>
        Status.Contains("失败", StringComparison.Ordinal) ||
        Status.Contains("错误", StringComparison.Ordinal) ||
        Status.Contains("为空", StringComparison.Ordinal);

    /// <summary>
    /// 是否正在调用 Jerky 引擎处理文档。
    /// </summary>
    public bool IsProcessing
    {
        get => _isProcessing;
        private set
        {
            if (_isProcessing == value)
            {
                return;
            }

            this.RaiseAndSetIfChanged(ref _isProcessing, value);
            this.RaisePropertyChanged(nameof(IsBusy));
        }
    }

    /// <summary>
    /// 是否正在读取模板书签。
    /// </summary>
    public bool IsLoading
    {
        get => _isLoading;
        private set
        {
            if (_isLoading == value)
            {
                return;
            }

            this.RaiseAndSetIfChanged(ref _isLoading, value);
            this.RaisePropertyChanged(nameof(IsBusy));
        }
    }

    public bool IsBusy => IsProcessing || IsLoading;

    /// <summary>
    /// 是否忽略书签末尾的数字，例如 Item1/Item2 都匹配 Item。
    /// </summary>
    public bool TrimNumber
    {
        get => _trimNumber;
        set
        {
            if (_trimNumber == value)
            {
                return;
            }

            this.RaiseAndSetIfChanged(ref _trimNumber, value);

            // 切换合并规则后自动按新规则重新生成表单，避免字段与模板不一致。
            if (!string.IsNullOrWhiteSpace(DocumentPath) && File.Exists(DocumentPath))
            {
                _ = LoadTemplateBookmarksAsync();
            }
        }
    }

    /// <summary>
    /// 处理时是否跳过没有填写值的字段。
    /// </summary>
    public bool SkipEmptyValues
    {
        get => _skipEmptyValues;
        set
        {
            if (_skipEmptyValues == value)
            {
                return;
            }

            this.RaiseAndSetIfChanged(ref _skipEmptyValues, value);
            this.RaisePropertyChanged(nameof(HasProcessableValues));
        }
    }

    /// <summary>
    /// 表单搜索关键字，只匹配字段名。
    /// </summary>
    public string SearchText
    {
        get => _searchText;
        set
        {
            if (string.Equals(_searchText, value, StringComparison.Ordinal))
            {
                return;
            }

            this.RaiseAndSetIfChanged(ref _searchText, value);
            RefreshFilteredFields();
        }
    }

    public string NewFieldName
    {
        get => _newFieldName;
        set => this.RaiseAndSetIfChanged(ref _newFieldName, value);
    }

    public string NewFieldValue
    {
        get => _newFieldValue;
        set => this.RaiseAndSetIfChanged(ref _newFieldValue, value);
    }

    /// <summary>
    /// 当前表单中的全部 KV 字段。
    /// </summary>
    public ObservableCollection<BookmarkItem> BookmarkItems { get; } = new();

    /// <summary>
    /// 经过搜索过滤后的字段，供表单列表绑定。
    /// </summary>
    public ObservableCollection<BookmarkItem> FilteredFields { get; } = new();

    public int FieldCount => BookmarkItems.Count;
    public int FilledCount => BookmarkItems.Count(item => !string.IsNullOrWhiteSpace(item.Value));
    public int TemplateFieldCount => BookmarkItems.Count(item => item.IsTemplateField);
    public int CustomFieldCount => BookmarkItems.Count(item => !item.IsTemplateField);

    public string FieldBreakdown => $"模板 {TemplateFieldCount} · 自定义 {CustomFieldCount}";
    public string SummaryLabel => $"{FieldCount} 字段 · {FilledCount} 已填";

    public bool HasFields => BookmarkItems.Count > 0;
    public bool HasNoFields => BookmarkItems.Count == 0;
    public bool HasNoVisibleFields => BookmarkItems.Count > 0 && FilteredFields.Count == 0;

    /// <summary>
    /// 是否有可处理的内容；关闭“跳过空值”时允许清空全部书签。
    /// </summary>
    public bool HasProcessableValues => FilledCount > 0 || !SkipEmptyValues;

    public ReactiveCommand<Unit, Unit> SelectDocumentCommand { get; }
    public ReactiveCommand<Unit, Unit> LoadTemplateBookmarksCommand { get; }
    public ReactiveCommand<Unit, Unit> AddFieldCommand { get; }
    public ReactiveCommand<Unit, Unit> ImportJsonCommand { get; }
    public ReactiveCommand<Unit, Unit> ExportJsonCommand { get; }
    public ReactiveCommand<Unit, Unit> ProcessDocumentCommand { get; }

    // 文件选择/保存委托由视图注入，避免 ViewModel 直接依赖 Avalonia。
    public delegate Task<string> FileSelectionDelegate();
    public delegate Task<string?> JsonFileSelectionDelegate();
    public delegate Task<string?> JsonFileSaveDelegate(string suggestedFileName);

    public FileSelectionDelegate? FileSelector { get; set; }
    public JsonFileSelectionDelegate? JsonFileSelector { get; set; }
    public JsonFileSaveDelegate? JsonFileSaver { get; set; }

    private IObservable<bool> CanRunWhenIdle()
    {
        return this.WhenAnyValue(
            x => x.IsProcessing,
            x => x.IsLoading,
            (processing, loading) => !processing && !loading);
    }

    private async Task SelectDocumentAsync()
    {
        if (FileSelector == null)
        {
            Status = "不可用";
            return;
        }

        try
        {
            Status = "选择模板";
            var selectedPath = await FileSelector();

            if (string.IsNullOrWhiteSpace(selectedPath))
            {
                Status = "未选择";
                return;
            }

            DocumentPath = selectedPath;
            await LoadTemplateBookmarksAsync();
        }
        catch (Exception exception)
        {
            Status = $"选择失败：{exception.Message}";
        }
    }

    private async Task LoadTemplateBookmarksAsync()
    {
        if (IsProcessing)
        {
            return;
        }

        if (IsLoading)
        {
            // 例如加载过程中切换了 TrimNumber，等当前加载结束后再刷新一次。
            _reloadRequested = true;
            return;
        }

        if (string.IsNullOrWhiteSpace(DocumentPath) || !File.Exists(DocumentPath))
        {
            Status = "未选择模板";
            return;
        }

        IsLoading = true;

        try
        {
            Status = "载入中";

            var engine = new JerkyEngine(DocumentPath);
            var names = await engine.GetBookmarkNamesAsync();

            RebuildFields(names);

            if (names.Count == 0)
            {
                Status = "无书签";
                return;
            }

            Status = "就绪";
        }
        catch (Exception exception)
        {
            Status = $"载入失败：{exception.Message}";
        }
        finally
        {
            IsLoading = false;

            if (_reloadRequested)
            {
                _reloadRequested = false;
                _ = LoadTemplateBookmarksAsync();
            }
        }
    }

    private void RebuildFields(IReadOnlyList<string> bookmarkNames)
    {
        var customFields = BookmarkItems
            .Where(item => !item.IsTemplateField)
            .Select(item => new BookmarkItem(item.Name, item.Value, isTemplateField: false))
            .ToList();

        var exactValues = new Dictionary<string, string>(StringComparer.Ordinal);
        var normalizedValues = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var item in BookmarkItems)
        {
            exactValues[item.Name] = item.Value;

            var normalizedName = item.Name.RemoveTrailingDigits();

            if (!string.IsNullOrWhiteSpace(normalizedName) &&
                (!normalizedValues.TryGetValue(normalizedName, out var current) ||
                 (string.IsNullOrWhiteSpace(current) && !string.IsNullOrWhiteSpace(item.Value))))
            {
                normalizedValues[normalizedName] = item.Value;
            }
        }

        var fields = TrimNumber
            ? bookmarkNames
                .Select(name => name.RemoveTrailingDigits())
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct(StringComparer.Ordinal)
                .ToList()
            : bookmarkNames
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .ToList();

        ClearFields();

        foreach (var field in fields)
        {
            AddFieldItem(new BookmarkItem(
                field,
                ResolvePreservedValue(field, exactValues, normalizedValues),
                isTemplateField: true));
        }

        foreach (var customField in customFields)
        {
            if (BookmarkItems.Any(item => string.Equals(item.Name, customField.Name, StringComparison.Ordinal)))
            {
                continue;
            }

            AddFieldItem(customField);
        }

        RefreshFilteredFields();
        RaiseStatsChanged();
    }

    private string ResolvePreservedValue(
        string field,
        IReadOnlyDictionary<string, string> exactValues,
        IReadOnlyDictionary<string, string> normalizedValues)
    {
        if (exactValues.TryGetValue(field, out var exactValue) &&
            !string.IsNullOrEmpty(exactValue))
        {
            return exactValue;
        }

        if (TrimNumber &&
            normalizedValues.TryGetValue(field, out var normalizedValue) &&
            !string.IsNullOrEmpty(normalizedValue))
        {
            return normalizedValue;
        }

        return exactValue ?? string.Empty;
    }

    private void ClearFields()
    {
        foreach (var item in BookmarkItems)
        {
            item.PropertyChanged -= OnFieldPropertyChanged;
        }

        BookmarkItems.Clear();
        FilteredFields.Clear();
    }

    private void AddFieldItem(BookmarkItem item)
    {
        item.PropertyChanged += OnFieldPropertyChanged;
        BookmarkItems.Add(item);
    }

    private void OnFieldPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(BookmarkItem.Value))
        {
            RaiseStatsChanged();
        }
    }

    private void RefreshFilteredFields()
    {
        var keyword = SearchText.Trim();

        FilteredFields.Clear();

        foreach (var item in BookmarkItems)
        {
            if (keyword.Length == 0 ||
                item.Name.Contains(keyword, StringComparison.OrdinalIgnoreCase))
            {
                FilteredFields.Add(item);
            }
        }

        this.RaisePropertyChanged(nameof(HasNoVisibleFields));
    }

    private void RaiseStatsChanged()
    {
        this.RaisePropertyChanged(nameof(FieldCount));
        this.RaisePropertyChanged(nameof(FilledCount));
        this.RaisePropertyChanged(nameof(TemplateFieldCount));
        this.RaisePropertyChanged(nameof(CustomFieldCount));
        this.RaisePropertyChanged(nameof(FieldBreakdown));
        this.RaisePropertyChanged(nameof(SummaryLabel));
        this.RaisePropertyChanged(nameof(HasFields));
        this.RaisePropertyChanged(nameof(HasNoFields));
        this.RaisePropertyChanged(nameof(HasNoVisibleFields));
        this.RaisePropertyChanged(nameof(HasProcessableValues));
    }

    private void AddField()
    {
        var name = NewFieldName.Trim();

        if (string.IsNullOrWhiteSpace(name))
        {
            Status = "名称为空";
            return;
        }

        var existing = BookmarkItems.FirstOrDefault(
            item => string.Equals(item.Name, name, StringComparison.Ordinal));

        if (existing != null)
        {
            existing.Value = NewFieldValue;
            Status = "已更新";
        }
        else
        {
            AddFieldItem(new BookmarkItem(name, NewFieldValue, isTemplateField: false));

            if (SearchText.Length > 0)
            {
                SearchText = string.Empty;
            }
            else
            {
                RefreshFilteredFields();
            }

            RaiseStatsChanged();
            Status = "已添加";
        }

        NewFieldName = string.Empty;
        NewFieldValue = string.Empty;
    }

    /// <summary>
    /// 从表单中移除一个字段。模板字段可通过“重新加载字段”恢复。
    /// </summary>
    public void RemoveField(BookmarkItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (IsBusy)
        {
            return;
        }

        if (!BookmarkItems.Remove(item))
        {
            return;
        }

        item.PropertyChanged -= OnFieldPropertyChanged;
        FilteredFields.Remove(item);
        RaiseStatsChanged();
        Status = "已移除";
    }

    private async Task ImportJsonAsync()
    {
        if (JsonFileSelector == null)
        {
            Status = "不可用";
            return;
        }

        try
        {
            var path = await JsonFileSelector();

            if (string.IsNullOrWhiteSpace(path))
            {
                Status = "未选择";
                return;
            }

            var fileInfo = new FileInfo(path);

            if (fileInfo.Length > MaxJsonFileBytes)
            {
                Status = "文件过大";
                return;
            }

            var json = await File.ReadAllTextAsync(path);
            var values = KvJsonCodec.Deserialize(json);
            ApplyImportedValues(values);

            if (SearchText.Length > 0)
            {
                SearchText = string.Empty;
            }
            else
            {
                RefreshFilteredFields();
            }

            RaiseStatsChanged();

            Status = "已导入";
        }
        catch (KvJsonException exception)
        {
            Status = $"导入失败：{exception.Message}";
        }
        catch (Exception exception)
        {
            Status = $"导入失败：{exception.Message}";
        }
    }

    private void ApplyImportedValues(IReadOnlyList<KeyValuePair<string, string>> values)
    {
        foreach (var (name, value) in values)
        {
            var target = BookmarkItems.FirstOrDefault(
                item => string.Equals(item.Name, name, StringComparison.Ordinal));

            if (target == null && TrimNumber)
            {
                var normalizedName = name.RemoveTrailingDigits();

                if (!string.Equals(normalizedName, name, StringComparison.Ordinal))
                {
                    target = BookmarkItems.FirstOrDefault(
                        item => string.Equals(item.Name, normalizedName, StringComparison.Ordinal));
                }
            }

            if (target != null)
            {
                target.Value = value;
            }
            else
            {
                AddFieldItem(new BookmarkItem(name, value, isTemplateField: false));
            }
        }
    }

    private async Task ExportJsonAsync()
    {
        if (BookmarkItems.Count == 0)
        {
            Status = "无字段";
            return;
        }

        if (JsonFileSaver == null)
        {
            Status = "不可用";
            return;
        }

        try
        {
            var suggestedFileName = string.IsNullOrWhiteSpace(DocumentPath)
                ? "bookmarks.json"
                : $"{Path.GetFileNameWithoutExtension(DocumentPath)}.values.json";

            var path = await JsonFileSaver(suggestedFileName);

            if (string.IsNullOrWhiteSpace(path))
            {
                Status = "未选择";
                return;
            }

            if (string.IsNullOrEmpty(Path.GetExtension(path)))
            {
                path += ".json";
            }

            var json = KvJsonCodec.Serialize(BookmarkItems.Select(
                item => new KeyValuePair<string, string>(item.Name, item.Value)));

            await File.WriteAllTextAsync(path, json);
            Status = "已导出";
        }
        catch (KvJsonException exception)
        {
            Status = $"导出失败：{exception.Message}";
        }
        catch (Exception exception)
        {
            Status = $"导出失败：{exception.Message}";
        }
    }

    private async Task ProcessDocumentAsync()
    {
        if (string.IsNullOrWhiteSpace(DocumentPath) || !File.Exists(DocumentPath))
        {
            Status = "未选择模板";
            return;
        }

        if (BookmarkItems.Count == 0)
        {
            Status = "无字段";
            return;
        }

        var replacements = new Dictionary<string, object>(StringComparer.Ordinal);

        foreach (var item in BookmarkItems)
        {
            if (SkipEmptyValues && string.IsNullOrWhiteSpace(item.Value))
            {
                continue;
            }

            replacements[item.Name] = item.Value;
        }

        if (replacements.Count == 0)
        {
            Status = "无内容";
            return;
        }

        try
        {
            IsProcessing = true;
            Status = "处理中";

            var engine = new JerkyEngine(DocumentPath)
            {
                TrimNumber = TrimNumber
            };

            var result = await engine.ReplaceBookmarksAsync(replacements);

            Status = result == 0 ? "无匹配" : $"已替换 {result}";
        }
        catch (Exception exception)
        {
            Status = $"处理失败：{exception.Message}";
        }
        finally
        {
            IsProcessing = false;
        }
    }
}
