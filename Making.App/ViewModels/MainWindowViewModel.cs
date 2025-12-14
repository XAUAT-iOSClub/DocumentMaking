using System.Collections.Generic;
using Avalonia.Collections;
using Making.App.Services;
using SukiUI.Dialogs;
using SukiUI.Toasts;

namespace Making.App.ViewModels;

public class MainWindowViewModel(
    PageNavigationService pageNavigationService,
    ThemeService themeService,
    PageIndexService pageIndexService,
    ISukiToastManager toastManager,
    ISukiDialogManager dialogManager)
    : ViewModelBase
{
    public PageNavigationService PageNavigationService { get; } = pageNavigationService;
    public ThemeService ThemeService { get; } = themeService;
    public PageIndexService PageIndexService { get; } = pageIndexService;
    
    public ISukiToastManager ToastManager { get; } = toastManager;
    public ISukiDialogManager DialogManager { get; } = dialogManager;
    
    // 初始化页面索引
    public MainWindowViewModel()
        : this(
            new PageNavigationService(new List<PageViewBase> { new HomePageModel(), new DocumentProcessingModel() }),
            new ThemeService(),
            new PageIndexService(),
            new SukiToastManager(),
            new SukiDialogManager())
    {
        InitializePageIndex();
    }
    
    private void InitializePageIndex()
    {
        // 将导航服务中的所有页面添加到索引服务中
        foreach (var page in PageNavigationService.Pages)
        {
            PageIndexService.AddPage(page);
        }
    }
}