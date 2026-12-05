using Avalonia.Media;
using TowerDefense.Core.Maps;

namespace TowerDefense.App.ViewModels;

public class CellViewModel : ViewModelBase
{
    public CellViewModel(CellType type)
    {
        Type = type;
    }

    public CellType Type { get; }

    public IBrush Fill => Type switch
    {
        CellType.Path => Brushes.SandyBrown,
        CellType.Buildable => Brushes.ForestGreen,
        CellType.Spawn => Brushes.MediumPurple,
        CellType.Base => Brushes.SteelBlue,
        _ => Brushes.DimGray
    };
}