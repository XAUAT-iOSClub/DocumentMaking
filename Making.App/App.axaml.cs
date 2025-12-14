using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Making.App.ViewModels;
using Making.App.ViewModels.PageModels;
using Making.App.Views;
using SukiUI.Dialogs;
using SukiUI.Toasts;

namespace Making.App;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // 假设MainWindowViewModel需要以下4个参数，需根据实际情况调整
            var viewModel = new MainWindowViewModel(
                pages: [new HomePageModel()],
                toastManager: new SukiToastManager(),
                dialogManager: new SukiDialogManager()
            );

            desktop.MainWindow = new MainWindow
            {
                DataContext = viewModel,
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}