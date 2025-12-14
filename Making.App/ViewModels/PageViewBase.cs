using Avalonia.Controls;

namespace Making.App.ViewModels;

public class PageViewBase : ViewModelBase
{
    public Control View { get; set; } = null!;
}