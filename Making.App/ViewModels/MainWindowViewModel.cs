using System.Diagnostics;
using System.Reactive;
using Making.App.Services;
using ReactiveUI;
using SukiUI.Dialogs;
using SukiUI.Toasts;

namespace Making.App.ViewModels;

public class MainWindowViewModel : ViewModelBase
{
    public PageNavigationService PageNavigationService { get; }
    public ThemeService ThemeService { get; }
    public PageIndexService PageIndexService { get; }

    public ISukiToastManager ToastManager { get; }
    public ISukiDialogManager DialogManager { get; }

    public ReactiveCommand<string, Unit> OpenLinkCommand { get; }

    public MainWindowViewModel(
        PageNavigationService pageNavigationService,
        ThemeService themeService,
        PageIndexService pageIndexService,
        ISukiToastManager toastManager,
        ISukiDialogManager dialogManager)
    {
        PageNavigationService = pageNavigationService;
        ThemeService = themeService;
        PageIndexService = pageIndexService;
        ToastManager = toastManager;
        DialogManager = dialogManager;

        OpenLinkCommand = ReactiveCommand.Create<string>(OpenLink);

        // 为每个页面注入侧边栏导航命令，并加入页面索引。
        foreach (var page in PageNavigationService.Pages)
        {
            page.ActivateCommand = ReactiveCommand.Create(() => PageNavigationService.NavigateTo(page));
            PageIndexService.AddPage(page);
        }
    }

    private static void OpenLink(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch
        {
            // 打开外部链接失败不应影响主程序运行
        }
    }
}
