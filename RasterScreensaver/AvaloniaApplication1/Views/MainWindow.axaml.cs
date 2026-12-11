using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using AvaloniaApplication1.ViewModels;
using Slideshow;

namespace AvaloniaApplication1.Views;

public partial class MainWindow : Window
{
    public MainWindow() => InitializeComponent();

    private MainViewModel ViewModel => (MainViewModel)DataContext!;

    internal async Task<string?> ChooseFolderAsync()
    {
        var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "Папка с изображениями",
            AllowMultiple = false
        });
        if (folders.Count == 0)
            return null;

        using var folder = folders[0];
        return folder.TryGetLocalPath() ?? throw new IOException("Выберите локальную папку.");
    }

    internal async Task<Settings?> OpenSettingsAsync()
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Открыть настройки",
            AllowMultiple = false,
            FileTypeFilter = [Dialogs.JsonType]
        });
        if (files.Count == 0)
            return null;

        using var file = files[0];
        await using var stream = await file.OpenReadAsync();
        return await Settings.ReadAsync(stream);
    }

    internal Task<bool> SaveSettingsAsync(Settings settings) => Dialogs.SaveAsync(this, settings);

    internal async Task ShowPlaybackAsync(Settings settings)
    {
        var viewer = await PlaybackWindow.CreateAsync(settings);
        if (!IsVisible)
        {
            viewer.DisposeUnshown();
            return;
        }

        viewer.Closed += (_, _) =>
        {
            ViewModel.Remember(settings, viewer.CurrentFile);
            Show();
            Activate();
        };
        viewer.Show();
        Hide();
    }

    private async void Help(object? sender, RoutedEventArgs e) =>
        await ViewModel.RunAsync(() => Dialogs.HelpAsync(this));

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key != Key.F1)
            return;

        e.Handled = true;
        Help(this, e);
    }
}
