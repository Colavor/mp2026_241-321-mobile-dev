namespace Slideshow;

public sealed class Playlist
{
    private static readonly HashSet<string> Formats = new(StringComparer.OrdinalIgnoreCase)
        { ".bmp", ".jpg", ".jpeg", ".png" };
    private readonly string[] _paths;
    public int FirstIndex { get; }

    public Playlist(Settings settings)
    {
        if (string.IsNullOrWhiteSpace(settings.FolderPath))
            throw new ArgumentException("Выберите папку с изображениями.");

        var images = Directory.EnumerateFiles(Path.GetFullPath(settings.FolderPath))
            .Where(file => Formats.Contains(Path.GetExtension(file)));

        if (settings.Order == ImageOrder.Name)
        {
            images = images.OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(Path.GetFileName, StringComparer.Ordinal);
        }

        _paths = images.ToArray();

        if (_paths.Length == 0)
            throw new InvalidDataException("В папке нет изображений JPG, JPEG, PNG или BMP.");

        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        FirstIndex = Math.Max(0, Array.FindIndex(_paths,
            file => string.Equals(Path.GetFileName(file), settings.CurrentImage, comparison)));
    }

    public IEnumerable<(int Index, string Path)> Walk(int position, int step, bool includeCurrent, bool loop = true)
    {
        for (int distance = includeCurrent ? 0 : 1; distance < _paths.Length; distance++)
        {
            int index = position + distance * step;
            if (!loop && (index < 0 || index >= _paths.Length))
                yield break;

            index = (index + _paths.Length) % _paths.Length;
            yield return (index, _paths[index]);
        }
    }
}
