using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using AvaloniaApplication1.Playback;
using Slideshow;

namespace AvaloniaApplication1.Views;

internal sealed class PlaybackWindow : Window
{
    private readonly Settings _settings;
    private readonly PlaybackSession _session;
    private bool _dialog;

    private PlaybackWindow(Settings settings, FrameSurface surface, PlaybackSession session)
    {
        _settings = settings;
        _session = session;
        Title = "Показ изображений";
        SystemDecorations = SystemDecorations.None;
        WindowState = WindowState.FullScreen;
        Content = surface;
        Opened += (_, _) =>
        {
            surface.Focus();
            _session.Start();
        };
        AddHandler(KeyDownEvent, HandleKey, RoutingStrategies.Tunnel);
        Closed += (_, _) => _session.Dispose();
    }

    internal string CurrentFile => _session.CurrentFile;

    internal static async Task<PlaybackWindow> CreateAsync(Settings settings)
    {
        var surface = new FrameSurface { Focusable = true };
        var session = await PlaybackSession.CreateAsync(settings, surface.Update);
        return new PlaybackWindow(settings, surface, session);
    }

    internal void DisposeUnshown() => _session.Dispose();

    private async void HandleKey(object? sender, KeyEventArgs e)
    {
        if (_dialog)
            return;

        switch (e.Key)
        {
            case Key.Escape:
                e.Handled = true;
                Close();
                return;
            case Key.Left:
            case Key.Right:
                e.Handled = true;
                _session.Move(e.Key == Key.Left ? -1 : 1);
                return;
        }

        bool save = e.Key == Key.S && e.KeyModifiers == KeyModifiers.Control;
        if (e.Key != Key.F1 && !save)
            return;

        e.Handled = true;
        _dialog = true;
        _session.Pause();
        try
        {
            if (save)
                await Dialogs.SaveAsync(this, _settings with { Mode = Mode.Demonstration, CurrentImage = CurrentFile });
            else
                await Dialogs.HelpAsync(this);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            await Dialogs.MessageAsync(this, "Не удалось сохранить настройки", error.Message);
        }
        finally
        {
            _dialog = false;
            _session.Resume();
        }
    }
}
