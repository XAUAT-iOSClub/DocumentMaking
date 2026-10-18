using Avalonia.Styling;
using ReactiveUI;

namespace Making.App.Services;

public class ThemeService : ReactiveObject
{
    private ThemeVariant _systemThemeVariant = ThemeVariant.Default;
    private bool _followSystemTheme = true;

    public string CurrentThemeName
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = "Blue";

    public ThemeVariant SystemThemeVariant
    {
        get => _systemThemeVariant;
        set => this.RaiseAndSetIfChanged(ref _systemThemeVariant, value);
    }

    public bool FollowSystemTheme
    {
        get => _followSystemTheme;
        set
        {
            if (_followSystemTheme == value)
            {
                return;
            }

            this.RaiseAndSetIfChanged(ref _followSystemTheme, value);

            if (value)
            {
                ApplySystemTheme();
            }
        }
    }

    public void SetTheme(string themeName)
    {
        CurrentThemeName = themeName;
        FollowSystemTheme = false;
    }

    public void ApplySystemTheme()
    {
        if (FollowSystemTheme)
        {
            // 系统主题变化时，根据需要更新当前主题
            // 这里可以根据 SystemThemeVariant 调整主题色调
        }
    }

    public void ToggleSystemThemeFollow()
    {
        FollowSystemTheme = !FollowSystemTheme;
    }

    public void UpdateSystemThemeVariant(ThemeVariant variant)
    {
        SystemThemeVariant = variant;
        if (FollowSystemTheme)
        {
            ApplySystemTheme();
        }
    }
}