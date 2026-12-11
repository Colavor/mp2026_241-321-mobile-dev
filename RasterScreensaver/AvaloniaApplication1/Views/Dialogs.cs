using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using Slideshow;

namespace AvaloniaApplication1.Views;

internal static class Dialogs
{
    internal static FilePickerFileType JsonType { get; } = new("JSON") { Patterns = ["*.json"] };

    internal static async Task<bool> SaveAsync(Window owner, Settings settings)
    {
        using var file = await owner.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Сохранить настройки",
            SuggestedFileName = "screensaver",
            DefaultExtension = "json",
            FileTypeChoices = [JsonType],
            ShowOverwritePrompt = true
        });
        if (file is null)
            return false;

        if (file.TryGetLocalPath() is string path)
        {
            await settings.WriteFileAsync(path);
        }
        else
        {
            await using var stream = await file.OpenWriteAsync();
            if (stream.CanSeek)
                stream.SetLength(0);
            await settings.WriteAsync(stream);
        }
        return true;
    }

    internal static Task HelpAsync(Window owner) => MessageAsync(owner, "Управление заставкой",
        "← / →   Предыдущая или следующая картинка\nEsc   Вернуться к настройкам\nF1   Справка\nCtrl+S   Сохранить настройки и текущий кадр\n\n"
        + "Поддерживаются JPG, JPEG, PNG и BMP. Порядок задаётся в настройках.\n\n"
        + "--folder ПАПКА   Выбрать папку\n--settings ФАЙЛ   Загрузить JSON\n--interval 2.5   Интервал в секундах\n--order name|folder   Порядок картинок\n--transition Wipe   Эффект перехода\n--manual   Только стрелками\n--start   Начать показ");

    internal static Task MessageAsync(Window owner, string title, string message)
    {
        var ok = new Button { Content = "Закрыть", IsDefault = true, IsCancel = true };
        var dialog = new Window
        {
            Title = title,
            Width = 480,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false,
            Content = new StackPanel
            {
                Margin = new Thickness(24), Spacing = 18,
                Children = { new TextBlock { Text = message, TextWrapping = Avalonia.Media.TextWrapping.Wrap }, ok }
            }
        };
        ok.Click += (_, _) => dialog.Close();
        return dialog.ShowDialog(owner);
    }
}
