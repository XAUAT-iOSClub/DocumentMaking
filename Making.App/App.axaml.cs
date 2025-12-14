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
            // 从服务提供商获取MainWindowViewModel
            var viewModel = _serviceProvider.GetRequiredService<MainWindowViewModel>();

            desktop.MainWindow = new MainWindow
            {
                DataContext = viewModel,
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
    
    private void ConfigureServices(ServiceCollection services)
    {
        // 初始化页面列表
        var pages = new List<PageViewBase>
        {
            new HomePageModel() { Title = "首页", Description = "应用程序主页" }
        };
        
        // 注册单例服务
        services.AddSingleton<List<PageViewBase>>(pages);
        services.AddSingleton<PageNavigationService>();
        services.AddSingleton<ThemeService>();
        services.AddSingleton<PageIndexService>();
        
        // 注册SukiUI服务
        services.AddSingleton<ISukiToastManager, SukiToastManager>();
        services.AddSingleton<ISukiDialogManager, SukiDialogManager>();
        
        // 注册ViewModel
        services.AddSingleton<MainWindowViewModel>();
    }
    
    // 移除OnExit方法，改为在MainWindow关闭时清理资源
}