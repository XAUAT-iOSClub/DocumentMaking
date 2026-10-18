using System;
using System.Collections.Generic;
using System.Windows.Input;
using Avalonia.Controls;
using Material.Icons;
using ReactiveUI;

namespace Making.App.ViewModels;

public class PageViewBase : ViewModelBase
{
    private string _title = "Unnamed Page";
    private string _description = string.Empty;
    private string _category = string.Empty;
    private readonly List<string> _tags = new();
    private bool _isActive;
    
    public Control View { get; set; } = null!;

    /// <summary>
    /// 侧边栏使用的图标。
    /// </summary>
    public MaterialIconKind IconKind { get; set; } = MaterialIconKind.FileDocumentOutline;

    /// <summary>
    /// 当前是否在侧边栏中处于选中状态。
    /// </summary>
    public bool IsActive
    {
        get => _isActive;
        set => this.RaiseAndSetIfChanged(ref _isActive, value);
    }

    /// <summary>
    /// 点击侧边栏时执行的导航命令，由主窗口 ViewModel 注入。
    /// </summary>
    public ICommand? ActivateCommand { get; set; }
    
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