using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using TowerDefense.Core.Enemies;

namespace TowerDefense.App.ViewModels;

public partial class EnemyViewModel : ViewModelBase
{
    public const double CellSize = 40;   // taille d'une case à l'écran, en pixels

    public EnemyViewModel(Enemy enemy)
    {
        Enemy = enemy;
        Size = enemy.Type?.Name switch   // diamètre du rond qui représente l'ennemi
        {
            "Tank" => 30,
            "Drake" => 34,
            "Archer" => 18,
            _ => 24             // Warrior ou ennemi sans type
        };
        Refresh();
    }

    // ───────────── Apparence ─────────────

    public Enemy Enemy { get; }
    public double Size { get; }

    public string Letter => Enemy.Type?.Name[..1] ?? "?";

    public IBrush Fill => Enemy.Type?.Name switch
    {
        "Warrior" => Brushes.Crimson,
        "Archer" => Brushes.LimeGreen,
        "Tank" => Brushes.DimGray,
        "Drake" => Brushes.Purple,
        _ => Brushes.Crimson
    };

    // ───────────── Mis à jour à chaque tick ─────────────

    [ObservableProperty]
    private double _left;

    [ObservableProperty]
    private double _top;

    [ObservableProperty]
    private double _healthBarWidth;

    // Appelée à chaque tick par le MainViewModel, après game.Update(...)
    public void Refresh()
    {
        // + (CellSize - Size) / 2 : on centre le rond dans la case
        Left = Enemy.Position.X * CellSize + (CellSize - Size) / 2;
        Top = Enemy.Position.Y * CellSize + (CellSize - Size) / 2;
        HealthBarWidth = Size * Enemy.Health / (double)Enemy.MaxHealth;
    }
}
