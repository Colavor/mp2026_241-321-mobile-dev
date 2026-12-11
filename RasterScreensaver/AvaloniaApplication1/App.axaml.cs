using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using AvaloniaApplication1.ViewModels;
using AvaloniaApplication1.Views;

namespace AvaloniaApplication1;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var window = new MainWindow();
            var viewModel = new MainViewModel(window.ChooseFolderAsync, window.OpenSettingsAsync,
                window.SaveSettingsAsync, window.ShowPlaybackAsync);
            window.DataContext = viewModel;

            if (desktop.Args is { Length: > 0 } args)
                window.Opened += async (_, _) => await viewModel.ApplyArgumentsAsync(args);

            desktop.MainWindow = window;
        }
        base.OnFrameworkInitializationCompleted();
    }
}
