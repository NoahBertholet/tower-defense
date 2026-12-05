using CommunityToolkit.Mvvm.ComponentModel;
using TowerDefense.Core.Enemies;

namespace TowerDefense.App.ViewModels;

public partial class EnemyViewModel : ViewModelBase
{
    public const double CellSize = 40;   // taille d'une case à l'écran, en pixels
    public const double Size = 24;       // diamètre du rond qui représente l'ennemi

    public EnemyViewModel(Enemy enemy)
    {
        Enemy = enemy;
        Refresh();
    }

    public Enemy Enemy { get; }

    [ObservableProperty]
    private double _left;

    [ObservableProperty]
    private double _top;

    // Appelée à chaque tick par le MainViewModel, après game.Update(...)
    public void Refresh()
    {
        // + (CellSize - Size) / 2 : on centre le rond dans la case
        Left = Enemy.Position.X * CellSize + (CellSize - Size) / 2;
        Top = Enemy.Position.Y * CellSize + (CellSize - Size) / 2;
    }
}