using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using ChessPgnNavigator.Models;

namespace ChessPgnNavigator.Services;

public static class ChessMoveService
{
    private static readonly Regex San = new(
        @"^(?<piece>[KQRBN])?(?<file>[a-h])?(?<rank>[1-8])?(?<capture>x)?(?<to>[a-h][1-8])(?:=?(?<promotion>[QRBN]))?$");

    public static List<ChessPosition> Replay(ChessGame game)
    {
        string fen = game.GetTag("FEN");
        if (game.GetTag("SetUp") == "1" && fen.Length == 0)
            throw new FormatException("Тег SetUp требует начальную позицию FEN.");

        ChessPosition position = ChessPosition.FromFen(fen.Length == 0 ? ChessPosition.InitialFen : fen);
        var positions = new List<ChessPosition> { position };

        foreach (string san in game.Moves)
        {
            position = Apply(position, san);
            positions.Add(position);
        }

        return positions;
    }

    public static ChessPosition Apply(ChessPosition position, string notation)
    {
        string move = notation.TrimEnd('+', '#').Replace('0', 'O');
        if (move == "O-O" || move == "O-O-O")
            return Castle(position, move == "O-O") ?? throw InvalidMove(position, notation);

        Match match = San.Match(move);
        if (!match.Success)
            throw InvalidMove(position, notation);

        string pieceName = match.Groups["piece"].Value;
        char kind = pieceName.Length == 0 ? 'P' : pieceName[0];
        string sourceFile = match.Groups["file"].Value;
        string sourceRank = match.Groups["rank"].Value;
        bool capture = match.Groups["capture"].Success;
        int to = ChessPosition.SquareIndex(match.Groups["to"].Value);
        string promotion = match.Groups["promotion"].Value;
        bool needsPromotion = kind == 'P' && to / 8 == (position.WhiteToMove ? 7 : 0);

        if (needsPromotion != (promotion.Length > 0) ||
            (kind == 'P' && (sourceRank.Length != 0 || capture != (sourceFile.Length != 0))))
            throw InvalidMove(position, notation);

        string squares = position.Squares;
        char piece = ForSide(kind, position.WhiteToMove);
        char target = squares[to];
        if (target != '.' && (char.IsUpper(target) == position.WhiteToMove || char.ToUpperInvariant(target) == 'K'))
            throw InvalidMove(position, notation);

        bool enPassant = kind == 'P' && capture && target == '.' && to == position.EnPassant;
        if (capture != (target != '.' || enPassant))
            throw InvalidMove(position, notation);

        ChessPosition? result = null;
        for (int from = 0; from < squares.Length; from++)
        {
            if (from == to || squares[from] != piece ||
                (sourceFile.Length > 0 && from % 8 != sourceFile[0] - 'a') ||
                (sourceRank.Length > 0 && from / 8 != sourceRank[0] - '1'))
                continue;

            if (!CanReach(position, kind, from, to, capture, enPassant))
                continue;

            char[] changed = squares.ToCharArray();
            changed[from] = '.';
            changed[to] = promotion.Length == 0 ? piece : ForSide(promotion[0], position.WhiteToMove);
            if (enPassant)
                changed[(from / 8) * 8 + to % 8] = '.';

            string nextSquares = new(changed);

            if (InCheck(nextSquares, position.WhiteToMove))
                continue;
            if (result != null)
                throw InvalidMove(position, notation);

            int nextTarget = kind == 'P' && Math.Abs(from - to) == 16 ? (from + to) / 2 : -1;
            string rights = UpdateCastling(position, from, to);
            result = NextPosition(position, nextSquares, rights, nextTarget, from, to);
        }

        return result ?? throw InvalidMove(position, notation);
    }

    private static bool CanReach(ChessPosition position, char kind, int from, int to, bool capture, bool enPassant)
    {
        if (kind != 'P')
            return Attacks(position.Squares, from, to);

        int direction = position.WhiteToMove ? 1 : -1;
        int dx = to % 8 - from % 8;
        int dy = to / 8 - from / 8;

        if (capture)
        {
            if (Math.Abs(dx) != 1 || dy != direction)
                return false;
            int capturedSquare = to - direction * 8;
            return !enPassant || position.Squares[capturedSquare] == ForSide('P', !position.WhiteToMove);
        }

        if (dx != 0)
            return false;
        if (dy == direction)
            return true;

        int startRank = position.WhiteToMove ? 1 : 6;
        return from / 8 == startRank && dy == 2 * direction && position.Squares[from + 8 * direction] == '.';
    }

    private static bool Attacks(string squares, int from, int to)
    {
        if (from == to)
            return false;

        char piece = squares[from];
        int dx = to % 8 - from % 8;
        int dy = to / 8 - from / 8;
        int x = Math.Abs(dx);
        int y = Math.Abs(dy);
        bool straight = x == 0 || y == 0;
        bool diagonal = x == y;

        switch (char.ToUpperInvariant(piece))
        {
            case 'P': return x == 1 && dy == (char.IsUpper(piece) ? 1 : -1);
            case 'N': return x * y == 2;
            case 'K': return x <= 1 && y <= 1;
            case 'B': return diagonal && PathIsClear(squares, from, to, dx, dy);
            case 'R': return straight && PathIsClear(squares, from, to, dx, dy);
            case 'Q': return (straight || diagonal) && PathIsClear(squares, from, to, dx, dy);
            default: return false;
        }
    }

    private static bool PathIsClear(string squares, int from, int to, int dx, int dy)
    {
        int step = Math.Sign(dx) + 8 * Math.Sign(dy);
        for (int square = from + step; square != to; square += step)
        {
            if (squares[square] != '.')
                return false;
        }
        return true;
    }

    private static bool InCheck(string squares, bool white)
    {
        int king = squares.IndexOf(ForSide('K', white));
        for (int from = 0; from < squares.Length; from++)
        {
            char piece = squares[from];
            if (piece != '.' && char.IsUpper(piece) != white && Attacks(squares, from, king))
                return true;
        }

        return false;
    }

    private static ChessPosition? Castle(ChessPosition position, bool shortSide)
    {
        bool white = position.WhiteToMove;
        char king = ForSide('K', white);
        char rook = ForSide('R', white);
        char right = ForSide(shortSide ? 'K' : 'Q', white);
        int row = white ? 0 : 56;
        int from = row + 4;
        int rookFrom = row + (shortSide ? 7 : 0);
        int direction = shortSide ? 1 : -1;
        int middle = from + direction;
        int to = middle + direction;
        string squares = position.Squares;

        if (!position.Castling.Contains(right) || squares[from] != king || squares[rookFrom] != rook ||
            !PathIsClear(squares, from, rookFrom, direction, 0) || InCheck(squares, white))
            return null;


        char[] changed = squares.ToCharArray();
        changed[from] = '.';
        changed[middle] = king;
        if (InCheck(new string(changed), white))
            return null;

        changed[middle] = rook;
        changed[rookFrom] = '.';
        changed[to] = king;
        string nextSquares = new(changed);
        if (InCheck(nextSquares, white))
            return null;

        return NextPosition(position, nextSquares, UpdateCastling(position, from, to), -1, from, to);
    }

    private static string UpdateCastling(ChessPosition position, int from, int to)
    {
        string rights = position.Castling;
        if (position.Squares[from] == 'K') rights = rights.Replace("K", "").Replace("Q", "");
        if (position.Squares[from] == 'k') rights = rights.Replace("k", "").Replace("q", "");
        if (from == 0 || to == 0) rights = rights.Replace("Q", "");
        if (from == 7 || to == 7) rights = rights.Replace("K", "");
        if (from == 56 || to == 56) rights = rights.Replace("q", "");
        if (from == 63 || to == 63) rights = rights.Replace("k", "");
        return rights;
    }

    private static ChessPosition NextPosition(ChessPosition position, string squares, string rights,
        int enPassant, int from, int to)
    {
        int number = position.WhiteToMove ? position.MoveNumber : position.MoveNumber + 1;
        bool pawnMove = char.ToUpperInvariant(position.Squares[from]) == 'P';
        bool capture = position.Squares[to] != '.';
        int halfMoves = pawnMove || capture ? 0 : position.HalfMoves + 1;
        return new ChessPosition(squares, !position.WhiteToMove, rights, enPassant, number, from, to, halfMoves);
    }

    private static char ForSide(char piece, bool white) => white ? piece : char.ToLowerInvariant(piece);

    private static FormatException InvalidMove(ChessPosition position, string move)
    {
        string side = position.WhiteToMove ? "белые" : "чёрные";
        return new FormatException($"Некорректный ход {position.MoveNumber} ({side}): {move}.");
    }
}

