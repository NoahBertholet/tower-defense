using TowerDefense.Core.Towers;

namespace TowerDefense.App.ViewModels;

// Une zone de feu ne bouge pas : pas besoin d'ObservableProperty
public class BurningZoneViewModel : ViewModelBase
{
    public BurningZoneViewModel(BurningZone zone)
    {
        Zone = zone;
        Size = 2 * BurningZone.Radius * EnemyViewModel.CellSize;
        // (X + 0.5) * CellSize = centre de la case à l'écran
        Left = (zone.Center.X + 0.5) * EnemyViewModel.CellSize - Size / 2;
        Top = (zone.Center.Y + 0.5) * EnemyViewModel.CellSize - Size / 2;
    }

    public BurningZone Zone { get; }
    public double Size { get; }
    public double Left { get; }
    public double Top { get; }
}
