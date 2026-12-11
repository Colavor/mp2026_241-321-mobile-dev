using System;
using System.Text;

namespace ChessPgnNavigator.Models;

public sealed record ChessPosition(string Squares, bool WhiteToMove, string Castling,
    int EnPassant, int MoveNumber, int From = -1, int To = -1, int HalfMoves = 0)
{
    public const string InitialFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";

    public static int SquareIndex(string name)
    {
        if (name.Length != 2 || name[0] < 'a' || name[0] > 'h' || name[1] < '1' || name[1] > '8')
            return -1;

        return (name[1] - '1') * 8 + name[0] - 'a';
    }

    public static ChessPosition FromFen(string fen)
    {
        string[] fields = fen.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (fields.Length != 6 || (fields[1] != "w" && fields[1] != "b") ||
            !int.TryParse(fields[4], out int halfMoves) || halfMoves < 0 ||
            !int.TryParse(fields[5], out int number) || number < 1)
            throw InvalidFen();

        char[] squares = new string('.', 64).ToCharArray();
        string[] ranks = fields[0].Split('/');
        if (ranks.Length != 8)
            throw InvalidFen();

        int whiteKings = 0;
        int blackKings = 0;
        for (int rank = 0; rank < 8; rank++)
        {
            int file = 0;
            foreach (char symbol in ranks[7 - rank])
            {
                if (symbol >= '1' && symbol <= '8')
                {
                    file += symbol - '0';
                    if (file > 8)
                        throw InvalidFen();
                    continue;
                }

                if (file >= 8 || !"KQRBNPkqrbnp".Contains(symbol))
                    throw InvalidFen();
                if (symbol == 'K') whiteKings++;
                if (symbol == 'k') blackKings++;
                squares[rank * 8 + file] = symbol;
                file++;
            }
            if (file != 8)
                throw InvalidFen();
        }

        if (whiteKings != 1 || blackKings != 1)
            throw InvalidFen();

        string castling = fields[2] == "-" ? "" : fields[2];
        foreach (char right in castling)
        {
            if (!"KQkq".Contains(right) || castling.IndexOf(right) != castling.LastIndexOf(right))
                throw InvalidFen();
        }

        int target = SquareIndex(fields[3]);
        if (fields[3] != "-" &&
            (target < 0 || target / 8 != (fields[1] == "w" ? 5 : 2) || squares[target] != '.'))
            throw InvalidFen();

        return new ChessPosition(new string(squares), fields[1] == "w", castling, target, number, HalfMoves: halfMoves);
    }

    public string ToFen()
    {
        var board = new StringBuilder();
        for (int rank = 7; rank >= 0; rank--)
        {
            int empty = 0;
            for (int file = 0; file < 8; file++)
            {
                char piece = Squares[rank * 8 + file];
                if (piece == '.')
                {
                    empty++;
                    continue;
                }

                if (empty > 0)
                    board.Append(empty);
                board.Append(piece);
                empty = 0;
            }

            if (empty > 0)
                board.Append(empty);
            if (rank > 0)
                board.Append('/');
        }

        string side = WhiteToMove ? "w" : "b";
        var rights = new StringBuilder();
        foreach (char right in "KQkq")
            if (Castling.Contains(right))
                rights.Append(right);
        string castling = rights.Length == 0 ? "-" : rights.ToString();
        string target = EnPassant < 0 ? "-" : SquareName(EnPassant);
        return FormattableString.Invariant($"{board} {side} {castling} {target} {HalfMoves} {MoveNumber}");
    }

    public static string SquareName(int square) =>
        FormattableString.Invariant($"{(char)('a' + square % 8)}{square / 8 + 1}");

    private static FormatException InvalidFen() => new("Некорректная начальная позиция FEN.");
}

