using System.Collections.Generic;

namespace ChessPgnNavigator.Models;

public sealed class ChessGame
{
    public Dictionary<string, string> Tags { get; } = new(System.StringComparer.OrdinalIgnoreCase);
    public List<string> Moves { get; } = new();
    public List<ChessPosition> Positions { get; set; } = new();
    public string White => GetTag("White", "Белые неизвестны");
    public string Black => GetTag("Black", "Чёрные неизвестны");
    public string Date => GetTag("Date", "Дата неизвестна");
    public string Result => GetTag("Result", "*");

    public string GetTag(string name, string fallback = "")
    {
        if (Tags.TryGetValue(name, out string? value) && !string.IsNullOrWhiteSpace(value))
            return value;
        return fallback;
    }
}
