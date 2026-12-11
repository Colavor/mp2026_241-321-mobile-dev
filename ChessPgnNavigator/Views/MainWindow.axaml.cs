using System;
using System.ComponentModel;
using System.IO;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using ChessPgnNavigator.ViewModels;

namespace ChessPgnNavigator.Views;

public partial class MainWindow : Window
{
    private MainViewModel? viewModel;

    public MainWindow()
    {
        InitializeComponent();
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (viewModel != null)
            viewModel.PropertyChanged -= OnViewModelChanged;

        viewModel = DataContext as MainViewModel;
        if (viewModel != null)
            viewModel.PropertyChanged += OnViewModelChanged;
    }

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(MainViewModel.CurrentMoveRow) || viewModel == null)
            return;

        int row = viewModel.CurrentMoveRow;
        Dispatcher.UIThread.Post(() =>
        {
            if (row < 0)
                MoveScroll.ScrollToHome();
            else
                Moves.ContainerFromIndex(row)?.BringIntoView();
        }, DispatcherPriority.Loaded);
    }

    private async void OpenFileClick(object? sender, RoutedEventArgs e)
    {
        if (viewModel == null)
            return;

        try
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Открыть шахматные партии",
                AllowMultiple = false,
                FileTypeFilter = new[] { new FilePickerFileType("Шахматные партии PGN") { Patterns = new[] { "*.pgn" } } }
            });

            if (files.Count == 0)
                return;

            string? path = files[0].TryGetLocalPath();
            if (path == null)
                viewModel.ErrorMessage = "Не удалось получить путь к выбранному PGN-файлу.";
            else
                await viewModel.LoadFileAsync(path);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidOperationException or NotSupportedException)
        {
            viewModel.ErrorMessage = "Не удалось открыть окно выбора файла.";
        }
    }
}
