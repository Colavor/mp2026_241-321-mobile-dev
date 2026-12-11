using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using ChessPgnNavigator.ViewModels;
using ChessPgnNavigator.Views;

namespace ChessPgnNavigator;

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
            var viewModel = new MainViewModel();
            var window = new MainWindow { DataContext = viewModel };
            desktop.MainWindow = window;

            if (desktop.Args is { Length: > 0 } args)
                window.Opened += async (_, _) => await viewModel.LoadFileAsync(args[0]);
        }

        base.OnFrameworkInitializationCompleted();
    }
}
