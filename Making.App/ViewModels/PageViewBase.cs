using System.Collections.Generic;
using Avalonia.Controls;
using ReactiveUI;

namespace Making.App.ViewModels;

public class PageViewBase : ViewModelBase
{
    private string _title = "Unnamed Page";
    private string _description = string.Empty;
    private string _category = string.Empty;
    private readonly List<string> _tags = new();
    
    public Control View { get; set; } = null!;
    
    public string Title
    {
        get => _title;
        set => this.RaiseAndSetIfChanged(ref _title, value);
    }
    
    public string Description
    {
        get => _description;
        set => this.RaiseAndSetIfChanged(ref _description, value);
    }
    
    public string Category
    {
        get => _category;
        set => this.RaiseAndSetIfChanged(ref _category, value);
    }
    
    public IReadOnlyList<string> Tags => _tags.AsReadOnly();
    
    public void AddTag(string tag)
    {
        if (!_tags.Contains(tag))
        {
            _tags.Add(tag);
            this.RaisePropertyChanged(nameof(Tags));
        }
    }
    
    public void RemoveTag(string tag)
    {
        if (_tags.Remove(tag))
        {
            this.RaisePropertyChanged(nameof(Tags));
        }
    }
}