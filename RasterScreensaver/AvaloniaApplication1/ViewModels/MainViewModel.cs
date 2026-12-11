using System.Globalization;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Slideshow;

namespace AvaloniaApplication1.ViewModels;

public sealed partial class MainViewModel : ObservableObject
{
    private readonly Func<Task<string?>> _chooseFolder;
    private readonly Func<Task<Settings?>> _openSettings;
    private readonly Func<Settings, Task<bool>> _saveSettings;
    private readonly Func<Settings, Task> _showPlayback;
    private Settings _saved = new();

    internal MainViewModel(Func<Task<string?>> chooseFolder, Func<Task<Settings?>> openSettings,
        Func<Settings, Task<bool>> saveSettings, Func<Settings, Task> showPlayback)
    {
        _chooseFolder = chooseFolder;
        _openSettings = openSettings;
        _saveSettings = saveSettings;
        _showPlayback = showPlayback;
        Apply(_saved);
    }

    [ObservableProperty]
    public partial string? Folder { get; set; }

    [ObservableProperty]
    public partial string? Interval { get; set; }

    [ObservableProperty]
    public partial int EffectIndex { get; set; }

    [ObservableProperty]
    public partial int OrderIndex { get; set; }

    [ObservableProperty]
    public partial bool AutoAdvance { get; set; }

    [ObservableProperty]
    public partial bool LoopPlayback { get; set; }

    public string[] ImageOrders { get; } = ["По названию", "Как получены из папки"];

    [ObservableProperty]
    public partial string Status { get; set; } = "";

    [ObservableProperty]
    public partial bool Ready { get; set; } = true;

    public string[] Effects { get; } =
    [
        "Без перехода", "Появление", "Растворение", "Сдвиг", "Шторка", "Масштаб",
        "Мозаика", "Жалюзи", "Из центра", "Раздвижение", "Шахматная доска"
    ];

    [RelayCommand]
    private Task BrowseAsync() => RunAsync(async () =>
    {
        var folder = await _chooseFolder();
        if (folder is not null)
            Folder = folder;
    });

    [RelayCommand]
    private Task LoadAsync() => RunAsync(async () =>
    {
        var settings = await _openSettings();
        if (settings is null)
            return;

        Apply(settings);
        if (settings.Mode == Mode.Demonstration)
            await _showPlayback(Capture());
        else if (settings.CurrentImage is not null)
            Status = $"Продолжение с файла — {settings.CurrentImage}";
        else
            Status = "Настройки загружены.";
    });

    [RelayCommand]
    private Task SaveAsync() => RunAsync(async () =>
    {
        if (await _saveSettings(Capture()))
            Status = "Настройки сохранены.";
    });

    [RelayCommand]
    private Task StartAsync() => RunAsync(() => _showPlayback(Capture()));

    internal Task ApplyArgumentsAsync(string[] args) => RunAsync(async () =>
    {
        var options = Startup.Parse(args);
        var settings = new Settings();
        if (options.JsonFile is not null)
        {
            await using var stream = File.OpenRead(options.JsonFile);
            settings = await Settings.ReadAsync(stream);
        }
        if (options.Folder is not null)
            settings = settings.ChangeFolder(options.Folder);
        if (options.Order.HasValue)
            settings = settings with { Order = options.Order.Value };
        if (options.Transition.HasValue)
            settings = settings with { Transition = options.Transition.Value };
        if (options.Interval.HasValue)
            settings = settings with { IntervalSeconds = options.Interval.Value, AutoAdvance = true };
        if (options.Manual)
            settings = settings with { AutoAdvance = false };

        Apply(settings);
        if (options.Play)
            await _showPlayback(Capture());
    });

    internal void Remember(Settings settings, string file)
    {
        _saved = settings with { CurrentImage = file };
        Status = $"Последний кадр — {file}";
    }

    internal async Task RunAsync(Func<Task> action)
    {
        if (!Ready)
            return;

        Ready = false;
        Status = "";
        try
        {
            await action();
        }
        catch (Exception error) when (error is IOException or InvalidDataException or ArgumentException
            or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            Status = error.Message;
        }
        finally
        {
            Ready = true;
        }
    }

    private Settings Capture()
    {
        if (!decimal.TryParse(Interval, NumberStyles.Float, CultureInfo.CurrentCulture, out decimal seconds))
            throw new ArgumentException("Введите числовой интервал в секундах.");

        var settings = _saved.ChangeFolder(Folder ?? "") with
        {
            IntervalSeconds = seconds,
            Order = (ImageOrder)OrderIndex,
            AutoAdvance = AutoAdvance,
            LoopPlayback = LoopPlayback,
            Transition = (TransitionKind)EffectIndex,
            Mode = Mode.Settings
        };
        settings.Validate();
        return settings;
    }

    private void Apply(Settings settings)
    {
        _saved = settings;
        Folder = settings.FolderPath;
        Interval = settings.IntervalSeconds.ToString(CultureInfo.CurrentCulture);
        EffectIndex = (int)settings.Transition;
        OrderIndex = (int)settings.Order;
        AutoAdvance = settings.AutoAdvance;
        LoopPlayback = settings.LoopPlayback;
    }
}
