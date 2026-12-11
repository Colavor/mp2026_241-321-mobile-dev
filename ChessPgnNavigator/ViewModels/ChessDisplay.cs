using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ChessPgnNavigator.ViewModels;

public sealed record BoardCell(string Piece, string File, string Rank,
    IBrush Background, IBrush CoordinateColor, IBrush PieceColor, bool IsWhite);

public sealed record GameTag(string Name, string Value);

public sealed record MoveRow(int Number, MoveItem? White, MoveItem? Black);

public sealed partial class MoveItem(string notation, int step, int rowIndex) : ObservableObject
{
    public string Notation { get; } = notation;
    public int Step { get; } = step;
    public int RowIndex { get; } = rowIndex;

    [ObservableProperty]
    public partial bool IsCurrent { get; set; }
}


