using System.Collections.Generic;
using System.Linq;
using Avalonia.Collections;
using Making.App.Services;
using SukiUI.Dialogs;
using SukiUI.Models;
using SukiUI.Toasts;

namespace Making.App.ViewModels;

public class MainWindowViewModel(
    List<PageViewBase> pages,
    ISukiToastManager toastManager,
    ISukiDialogManager dialogManager)
    : ViewModelBase
{
    public List<PageViewBase> Pages { get; } = pages;

    public IAvaloniaReadOnlyList<SukiColorTheme> Themes { get; } = new AvaloniaList<SukiColorTheme>
    {
        ResetBehavior = ResetBehavior.Reset,
        Validate = null,
        Capacity = 0
    };


    public ISukiToastManager ToastManager { get; } = toastManager;
    public ISukiDialogManager DialogManager { get; } = dialogManager;

    public PageViewBase ActivePage { get; set; } = pages[0];
}