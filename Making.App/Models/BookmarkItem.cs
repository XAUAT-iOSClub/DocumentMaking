using ReactiveUI;

namespace Making.App.Models;

/// <summary>
/// KV 表单中的一行：书签名称（Key）与替换值（Value）。
/// </summary>
public sealed class BookmarkItem : ReactiveObject
{
    private string _value;

    public BookmarkItem(string name, string value = "", bool isTemplateField = true)
    {
        Name = name;
        _value = value ?? string.Empty;
        IsTemplateField = isTemplateField;
    }

    /// <summary>
    /// 书签名称，对应 Word 模板中的书签 Key。
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// 替换值，可由用户在表单中直接编辑。
    /// </summary>
    public string Value
    {
        get => _value;
        set => this.RaiseAndSetIfChanged(ref _value, value ?? string.Empty);
    }

    /// <summary>
    /// 是否来自当前模板书签。自定义字段在重新加载模板时会保留。
    /// </summary>
    public bool IsTemplateField { get; }

    /// <summary>
    /// 表单中展示的字段来源标签。
    /// </summary>
    public string KindLabel => IsTemplateField ? "模板字段" : "自定义";

    /// <summary>
    /// 是否为手动添加的字段。
    /// </summary>
    public bool IsCustomField => !IsTemplateField;
}
