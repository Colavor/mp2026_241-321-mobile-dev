using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Slideshow;

public enum TransitionKind { Instant, Fade, Crossfade, Slide, Wipe, Zoom, Mosaic, Blinds, Iris, Split, Checkerboard }
public enum ImageOrder { Name, Folder }
public enum Mode { Settings, Demonstration }

public sealed record Settings
{
    public string FolderPath { get; init; } = "";
    public decimal IntervalSeconds { get; init; } = 5;
    public TransitionKind Transition { get; init; } = TransitionKind.Fade;
    public ImageOrder Order { get; init; } = ImageOrder.Name;
    public bool AutoAdvance { get; init; } = true;
    public bool LoopPlayback { get; init; } = true;
    public Mode Mode { get; init; }
    public string? CurrentImage { get; init; }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
    };

    public void Validate()
    {
        if (IntervalSeconds is < 0.1m or > 86400m)
            throw new InvalidDataException("Введите интервал от 0,1 до 86 400 секунд.");
        if (FolderPath is null || !Enum.IsDefined(Transition) || !Enum.IsDefined(Mode) || !Enum.IsDefined(Order)
            || (CurrentImage != null && CurrentImage != Path.GetFileName(CurrentImage)))
            throw new InvalidDataException("Некорректные параметры заставки.");
    }

    public static async Task<Settings> ReadAsync(Stream stream)
    {
        var settings = await JsonSerializer.DeserializeAsync<Settings>(stream, JsonOptions)
            ?? throw new InvalidDataException("В файле нет настроек.");
        settings.Validate();
        return settings;
    }

    public Task WriteAsync(Stream stream)
    {
        Validate();
        return JsonSerializer.SerializeAsync(stream, this, JsonOptions);
    }

    public async Task WriteFileAsync(string path)
    {
        string temporary = Path.Combine(Path.GetDirectoryName(path)!, Path.GetRandomFileName());
        var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write);
        try
        {
            await using (stream)
                await WriteAsync(stream);

            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    public Settings ChangeFolder(string folder)
    {
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        bool same = string.Equals(FolderPath, folder, comparison);
        if (!same && !string.IsNullOrWhiteSpace(folder) && !string.IsNullOrWhiteSpace(FolderPath))
            same = string.Equals(Normalize(FolderPath), Normalize(folder), comparison);
        return this with { FolderPath = folder, CurrentImage = same ? CurrentImage : null };
    }

    private static string Normalize(string folder) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
}

public sealed record Startup(string? Folder, string? JsonFile, bool Play, decimal? Interval,
    ImageOrder? Order, TransitionKind? Transition, bool Manual)
{
    public static Startup Parse(string[] args)
    {
        string? folder = null;
        string? json = null;
        decimal? interval = null;
        ImageOrder? order = null;
        TransitionKind? transition = null;
        bool play = false;
        bool manual = false;

        for (int i = 0; i < args.Length; i++)
        {
            string option = args[i];
            switch (option)
            {
                case "--start":
                    play = true;
                    break;
                case "--manual":
                    manual = true;
                    break;
                case "--folder":
                    folder = ReadValue(args, ref i);
                    break;
                case "--settings":
                    json = ReadValue(args, ref i);
                    break;
                case "--interval":
                    string value = ReadValue(args, ref i);
                    if (!decimal.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out decimal seconds)
                        || seconds < 0.1m || seconds > 86400m)
                        throw new ArgumentException("Для --interval укажите число от 0.1 до 86400, например 2.5.");
                    interval = seconds;
                    break;
                case "--order":
                    string orderName = ReadValue(args, ref i).ToLowerInvariant();
                    if (orderName == "name")
                        order = ImageOrder.Name;
                    else if (orderName == "folder")
                        order = ImageOrder.Folder;
                    else
                        throw new ArgumentException("Для --order укажите name или folder.");
                    break;
                case "--transition":
                    string effect = ReadValue(args, ref i);
                    if (!Enum.GetNames<TransitionKind>().Contains(effect, StringComparer.OrdinalIgnoreCase))
                        throw new ArgumentException($"Неизвестный переход: {effect}.");
                    transition = Enum.Parse<TransitionKind>(effect, ignoreCase: true);
                    break;
                default:
                    throw new ArgumentException($"Неизвестный параметр {option}.");
            }
        }

        return new Startup(folder, json, play, interval, order, transition, manual);
    }

    private static string ReadValue(string[] args, ref int index)
    {
        string option = args[index];
        index++;
        if (index >= args.Length || string.IsNullOrWhiteSpace(args[index]) || args[index].StartsWith("--"))
            throw new ArgumentException($"Укажите значение после {option}.");

        return args[index];
    }
}
