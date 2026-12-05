using Avalonia.Media;
using TowerDefense.Core.Maps;

namespace TowerDefense.App.ViewModels;

public class CellViewModel : ViewModelBase
{
    public CellViewModel(GridPosition position, CellType type)
    {
        Position = position;
        Type = type;
    }

    public GridPosition Position { get; }   // utile pour savoir où poser une tour au clic
    public CellType Type { get; }

    public IBrush Fill => Type switch
    {
        CellType.Path => Brushes.SandyBrown,
        CellType.Buildable => Brushes.Gray,
        CellType.Spawn => Brushes.Red,
        CellType.Base => Brushes.SteelBlue,
        CellType.Empty => Brushes.ForestGreen,
        _ => Brushes.DimGray
    };

    // Traduit l'enum en booléen pour Classes.buildable dans le XAML
    public bool IsBuildable => Type == CellType.Buildable;
}
