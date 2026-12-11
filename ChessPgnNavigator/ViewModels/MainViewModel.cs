using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Media;
using ChessPgnNavigator.Models;
using ChessPgnNavigator.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ChessPgnNavigator.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    private static readonly IBrush LightCell = Brush.Parse("#EDEBDC");
    private static readonly IBrush DarkCell = Brush.Parse("#81977D");
    private static readonly IBrush LightHighlight = Brush.Parse("#F3D179");
    private static readonly IBrush DarkHighlight = Brush.Parse("#D9AC52");
    private static readonly IBrush WhitePiece = Brush.Parse("#FFF9E6");
    private static readonly IBrush BlackPiece = Brush.Parse("#192B27");

    private static readonly Dictionary<string, string> TagNames = new()
    {
        ["Event"] = "Турнир", ["Site"] = "Место", ["Date"] = "Дата", ["Round"] = "Раунд",
        ["White"] = "Белые", ["Black"] = "Чёрные", ["Result"] = "Результат",
        ["WhiteElo"] = "Рейтинг белых", ["BlackElo"] = "Рейтинг чёрных", ["ECO"] = "Код дебюта",
        ["Opening"] = "Дебют", ["SetUp"] = "Особая расстановка"
    };

    private readonly List<MoveItem> moveItems = new();
    private static readonly IReadOnlyList<ChessPosition> InitialPositions = new[] { ChessPosition.FromFen(ChessPosition.InitialFen) };
    private IReadOnlyList<ChessPosition> positions = InitialPositions;
    private MoveItem? currentMove;
    private int step;

    [ObservableProperty] public partial IReadOnlyList<ChessGame> Games { get; private set; } = Array.Empty<ChessGame>();
    [ObservableProperty] public partial ChessGame? SelectedGame { get; set; }
    [ObservableProperty] public partial IReadOnlyList<GameTag> Tags { get; private set; } = Array.Empty<GameTag>();
    [ObservableProperty] public partial IReadOnlyList<MoveRow> MoveRows { get; private set; } = Array.Empty<MoveRow>();
    [ObservableProperty] public partial IReadOnlyList<BoardCell> Cells { get; private set; } = Array.Empty<BoardCell>();
    [ObservableProperty] public partial string FileCaption { get; private set; } = "Файл не выбран";
    [ObservableProperty, NotifyPropertyChangedFor(nameof(HasError))]
    public partial string ErrorMessage { get; set; } = "";
    public bool HasError => ErrorMessage.Length > 0;
    [ObservableProperty] public partial string MoveCaption { get; private set; } = "";
    [ObservableProperty] public partial string CastlingCaption { get; private set; } = "";
    [ObservableProperty] public partial string FenCaption { get; private set; } = "";
    [ObservableProperty] public partial string EnPassantCaption { get; private set; } = "";
    [ObservableProperty] public partial string StepCaption { get; private set; } = "";
    [ObservableProperty] public partial bool IsLoading { get; private set; }
    [ObservableProperty] public partial int CurrentMoveRow { get; private set; } = -1;

    public MainViewModel()
    {
        ShowPosition(0);
    }

    public async Task LoadFileAsync(string path)
    {
        if (IsLoading)
            return;

        IsLoading = true;
        ErrorMessage = "";
        try
        {
            List<ChessGame> games = await Task.Run(() => ReadGames(path));
            Games = games;
            FileCaption = $"{Path.GetFileName(path)}   ·   Партий: {Games.Count}";
            SelectedGame = Games[0];
        }
        catch (FileNotFoundException)
        {
            ErrorMessage = "PGN-файл не найден.";
        }
        catch (DirectoryNotFoundException)
        {
            ErrorMessage = "Папка с PGN-файлом не найдена.";
        }
        catch (UnauthorizedAccessException)
        {
            ErrorMessage = "Нет доступа к PGN-файлу.";
        }
        catch (IOException)
        {
            ErrorMessage = "Не удалось прочитать PGN-файл.";
        }
        catch (FormatException error)
        {
            ErrorMessage = error.Message;
        }
        catch (ArgumentException)
        {
            ErrorMessage = "Указан некорректный путь к PGN-файлу.";
        }
        finally
        {
            IsLoading = false;
        }
    }

    private static List<ChessGame> ReadGames(string path)
    {
        List<ChessGame> games = PgnParser.ReadFile(path);
        for (int index = 0; index < games.Count; index++)
        {
            ChessGame game = games[index];
            try
            {
                game.Positions = ChessMoveService.Replay(game);
            }
            catch (FormatException error)
            {
                throw new FormatException($"Партия {index + 1}. {error.Message}", error);
            }
        }

        return games;
    }

    partial void OnSelectedGameChanged(ChessGame? value)
    {
        var tags = new List<GameTag>();
        var rows = new List<MoveRow>();
        moveItems.Clear();
        positions = value?.Positions ?? InitialPositions;

        if (value != null)
        {
            foreach (var tag in value.Tags)
            {
                string name = TagNames.TryGetValue(tag.Key, out string? label) ? label : tag.Key;
                tags.Add(new GameTag(name, tag.Value));
            }

            for (int index = 0; index < value.Moves.Count; index++)
            {
                ChessPosition beforeMove = positions[index];
                int rowIndex = beforeMove.WhiteToMove || rows.Count == 0 ? rows.Count : rows.Count - 1;
                var move = new MoveItem(value.Moves[index], index + 1, rowIndex);
                moveItems.Add(move);

                if (beforeMove.WhiteToMove)
                    rows.Add(new MoveRow(beforeMove.MoveNumber, move, null));
                else if (rows.Count == 0)
                    rows.Add(new MoveRow(beforeMove.MoveNumber, null, move));
                else
                    rows[^1] = rows[^1] with { Black = move };
            }
        }

        Tags = tags;
        MoveRows = rows;
        ShowPosition(0);
    }

    private bool CanGoBack() => step > 0;
    private bool CanGoForward() => step < positions.Count - 1;

    [RelayCommand(CanExecute = nameof(CanGoBack))]
    private void Start() => ShowPosition(0);

    [RelayCommand(CanExecute = nameof(CanGoBack))]
    private void Back() => ShowPosition(step - 1);

    [RelayCommand(CanExecute = nameof(CanGoForward))]
    private void Forward() => ShowPosition(step + 1);

    [RelayCommand(CanExecute = nameof(CanGoForward))]
    private void End() => ShowPosition(positions.Count - 1);

    [RelayCommand]
    private void SelectMove(MoveItem? move)
    {
        if (move != null && moveItems.Contains(move))
            ShowPosition(move.Step);
    }

    private void ShowPosition(int index)
    {
        step = index;
        StepCaption = $"Шаг {step} из {positions.Count - 1}";
        if (currentMove != null)
            currentMove.IsCurrent = false;
        currentMove = step == 0 ? null : moveItems[step - 1];
        if (currentMove != null)
            currentMove.IsCurrent = true;

        ChessPosition position = positions[step];
        Cells = MakeCells(position);
        UpdatePositionDetails(position);
        CurrentMoveRow = currentMove?.RowIndex ?? -1;
        StartCommand.NotifyCanExecuteChanged();
        BackCommand.NotifyCanExecuteChanged();
        ForwardCommand.NotifyCanExecuteChanged();
        EndCommand.NotifyCanExecuteChanged();
    }

    private void UpdatePositionDetails(ChessPosition position)
    {
        string side = position.WhiteToMove ? "белые" : "чёрные";
        MoveCaption = $"Ход {position.MoveNumber} · Ходят {side}";

        string white = DescribeCastling(position.Castling, 'K', 'Q');
        string black = DescribeCastling(position.Castling, 'k', 'q');
        CastlingCaption = $"Рокировка · Белые: {white} · Чёрные: {black}";

        int target = position.EnPassant;
        string square = target < 0 ? "нет" : ChessPosition.SquareName(target);
        EnPassantCaption = $"Клетка для взятия на проходе: {square}";
        FenCaption = position.ToFen();
    }

    private static string DescribeCastling(string rights, char shortRight, char longRight)
    {
        if (rights.Contains(shortRight))
            return rights.Contains(longRight) ? "короткая и длинная" : "короткая";
        return rights.Contains(longRight) ? "длинная" : "нет прав";
    }

    private static List<BoardCell> MakeCells(ChessPosition position)
    {
        var cells = new List<BoardCell>(64);
        for (int rank = 7; rank >= 0; rank--)
        {
            for (int file = 0; file < 8; file++)
            {
                int square = rank * 8 + file;
                char piece = position.Squares[square];
                bool white = char.IsUpper(piece);
                bool light = (file + rank) % 2 != 0;
                bool highlighted = square == position.From || square == position.To;
                IBrush background = light ? LightCell : DarkCell;
                if (highlighted)
                    background = light ? LightHighlight : DarkHighlight;

                string symbol = char.ToUpperInvariant(piece) switch
                {
                    'K' => "♚", 'Q' => "♛", 'R' => "♜", 'B' => "♝", 'N' => "♞", 'P' => "♟",
                    _ => ""
                };
                cells.Add(new BoardCell(symbol,
                    rank == 0 ? ((char)('a' + file)).ToString() : "",
                    file == 0 ? (rank + 1).ToString() : "",
                    background, light || highlighted ? BlackPiece : WhitePiece,
                    white ? WhitePiece : BlackPiece, white));
            }
        }

        return cells;
    }
}
