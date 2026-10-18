namespace Making.App.Models;

/// <summary>
/// 书签替换项：书签名与替换值。
/// </summary>
public sealed class BookmarkItem(string name, string value)
{
    public string Name { get; } = name;
    public string Value { get; } = value;
}
