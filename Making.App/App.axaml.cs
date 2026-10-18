using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Making.App.Services;
using Making.App.ViewModels;
using Making.App.Views;
using Material.Icons;
using Microsoft.Extensions.DependencyInjection;
using SukiUI.Dialogs;
using SukiUI.Toasts;

namespace Making.App;

public partial class App : Application
{
    private ServiceProvider? _serviceProvider;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        // 配置依赖注入
        var services = new ServiceCollection();
        ConfigureServices(services);

        _serviceProvider = services.BuildServiceProvider();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var viewModel = _serviceProvider.GetRequiredService<MainWindowViewModel>();

            desktop.MainWindow = new MainWindow
            {
                DataContext = viewModel,
            };

            desktop.Exit += (_, _) => _serviceProvider?.Dispose();
        }

        base.OnFrameworkInitializationCompleted();
    }

    private void ConfigureServices(ServiceCollection services)
    {
        // 注册单例服务
        services.AddSingleton<ThemeService>();
        services.AddSingleton<PageIndexService>();

        // 注册 SukiUI 服务
        services.AddSingleton<ISukiToastManager, SukiToastManager>();
        services.AddSingleton<ISukiDialogManager, SukiDialogManager>();

        // 页面列表依赖 SukiUI 服务，因此放在工厂中延迟创建
        services.AddSingleton<List<PageViewBase>>(_ =>
        {
            var homePage = new HomePageModel
            {
                Title = "概览",
                Description = "Making",
                Category = "主页",
                IconKind = MaterialIconKind.HomeOutline
            };
            homePage.AddTag("概览");

            var documentPage = new DocumentProcessingModel
            {
                IconKind = MaterialIconKind.FileDocumentOutline
            };
            documentPage.AddTag("模板");

            return new List<PageViewBase> { documentPage, homePage };
        });

        services.AddSingleton<PageNavigationService>();

        // 注册 ViewModel
        services.AddSingleton<MainWindowViewModel>();
    }
}
