using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using ChessPgnNavigator.Models;

namespace ChessPgnNavigator.Services;

public static class PgnParser
{
    private static readonly Regex Token = new(
        """\G(?:[\s\uFEFF]+|^%[^\r\n]*|;[^\r\n]*|\{[^}]*\}|\[\s*(?<tag>[A-Za-z0-9_]+)\s+"(?<value>(?:\\["\\]|[^"\\\r\n])*)"\s*\]|[()]|\$\d+|\d+\.{1,3}|[^\s\[\]{}();$]+)""",
        RegexOptions.Multiline);
    private static readonly Regex TagEscape = new("""\\(["\\])""");

    public static List<ChessGame> ReadFile(string path)
    {
        if (!string.Equals(Path.GetExtension(path), ".pgn", StringComparison.OrdinalIgnoreCase))
            throw new FormatException("Выберите файл с расширением .pgn.");

        byte[] bytes = File.ReadAllBytes(path);
        string text;

        try
        {
            text = new UTF8Encoding(false, true).GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            text = Encoding.Latin1.GetString(bytes);
        }

        return Parse(text.TrimStart('\uFEFF'));
    }

    public static List<ChessGame> Parse(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new FormatException("PGN-файл пуст.");

        var games = new List<ChessGame>();
        var game = new ChessGame();
        int depth = 0;
        int offset = 0;

        while (offset < text.Length)
        {
            Match match = Token.Match(text, offset);
            if (!match.Success)
                throw InvalidRecord(games.Count);

            offset += match.Length;
            string token = match.Value;
            char first = token[0];
            if (char.IsWhiteSpace(first) || first == '{' || first == ';' || first == '%' || first == '$')
                continue;

            if (token == "(")
            {
                depth++;
                continue;
            }

            if (token == ")")
            {
                if (depth == 0)
                    throw InvalidRecord(games.Count);
                depth--;
                continue;
            }

            if (depth > 0)
                continue;

            if (match.Groups["tag"].Success)
            {
                if (game.Moves.Count > 0)
                    throw InvalidRecord(games.Count);

                string tag = match.Groups["tag"].Value;
                string value = TagEscape.Replace(match.Groups["value"].Value, "$1");
                if (!game.Tags.TryAdd(tag, value))
                    throw InvalidRecord(games.Count);
                continue;
            }

            if (token is "1-0" or "0-1" or "1/2-1/2" or "*")
            {
                if (game.Tags.Count > 0 || game.Moves.Count > 0)
                {
                    if (game.GetTag("Result", token) != token)
                        throw new FormatException($"Партия {games.Count + 1}: результаты в заголовке и в списке ходов различаются.");
                    game.Tags["Result"] = token;
                    games.Add(game);
                    game = new ChessGame();
                }
                continue;
            }

            if (token.EndsWith('.') && char.IsDigit(first) || token == "e.p.")
                continue;

            string move = token.TrimEnd('!', '?');
            if (move.Length > 0)
                game.Moves.Add(move);
        }

        if (depth != 0)
            throw InvalidRecord(games.Count);

        if (game.Moves.Count > 0)
            throw new FormatException($"Партия {games.Count + 1}: после списка ходов укажите результат или *.");
        if (game.Tags.Count > 0 && games.Count > 0)
            throw InvalidRecord(games.Count);
        if (games.Count == 0)
            throw new FormatException("В файле нет шахматных партий.");

        return games;
    }

    private static FormatException InvalidRecord(int completed) =>
        new($"Партия {completed + 1}: некорректная запись PGN.");
}
