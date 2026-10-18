using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Making.App.Services;
using Making.App.ViewModels;
using Making.App.Views;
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
                Title = "首页",
                Description = "iOS Club 文档生成工具：选择 Word 模板并批量替换书签。",
                Category = "主页"
            };
            homePage.AddTag("概览");

            var documentPage = new DocumentProcessingModel();
            documentPage.AddTag("模板");

            return new List<PageViewBase> { homePage, documentPage };
        });

        services.AddSingleton<PageNavigationService>();

        // 注册 ViewModel
        services.AddSingleton<MainWindowViewModel>();
    }
}
