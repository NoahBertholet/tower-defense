using Avalonia;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using TowerDefense.Core.Towers;
using TowerDefense.Core.Towers.Targeting;

namespace TowerDefense.App.ViewModels;

public partial class TowerViewModel : ViewModelBase
{
    private const double CellSize = EnemyViewModel.CellSize;
    private const double FlashDuration = 0.15;   // durée d'affichage du tir, en secondes

    public TowerViewModel(Tower tower)
    {
        Tower = tower;
        Left = tower.Position.Column * CellSize;
        Top = tower.Position.Row * CellSize;
        Refresh();
    }

    // ───────────── Apparence sur la carte ─────────────

    public Tower Tower { get; }
    public double Left { get; }
    public double Top { get; }

    // Le canon de la base n'a pas de type : on l'affiche à part
    public string Letter => Tower.Type?.Name[..1] ?? "B";

    public IBrush Fill => Tower.Type?.Name switch
    {
        "Archer" => Brushes.DarkGreen,
        "Frost" => Brushes.DeepSkyBlue,
        "Mortier" => Brushes.OrangeRed,
        _ => Brushes.Black          // canon de la base
    };

    [ObservableProperty]
    private bool _isSelected;

    // La tour est dans une zone de godmode
    [ObservableProperty]
    private bool _isBoosted;

    // ───────────── Trait de tir ─────────────

    [ObservableProperty]
    private bool _isFiring;

    // Bout du trait de tir, relatif au coin haut-gauche de la case de la tour
    [ObservableProperty]
    private Point _shotEnd;

    // ───────────── Panneau de la tour sélectionnée ─────────────

    public string Name => Tower.Type?.Name ?? "Canon de la base";

    // Lit et change la stratégie de la vraie tour (dans Core)
    public ITargetingStrategy Targeting
    {
        get => Tower.Targeting;
        set
        {
            Tower.Targeting = value;
            OnPropertyChanged();
        }
    }

    public string LevelText => Tower.Type is null ? "Canon de la base" : $"Niveau {Tower.Level} / {Tower.MaxLevel}";
    public bool CanUpgrade => Tower.CanUpgrade;
    public bool CanSell => Tower.Type is not null;
    public string UpgradeText => $"Améliorer ({Tower.UpgradeCost} or)";
    public string SellText => $"Vendre (+{Tower.SellValue} or)";

    // ───────────── Méthodes ─────────────

    // Appelée à chaque tick, après game.Update(...)
    public void Refresh()
    {
        IsBoosted = Tower.DamageMultiplier > 1;

        IsFiring = Tower.LastTarget is not null && Tower.TimeSinceLastShot < FlashDuration;
        if (IsFiring)
        {
            var target = Tower.LastTarget!.Position;
            ShotEnd = new Point(target.X * CellSize + CellSize / 2 - Left,
                                target.Y * CellSize + CellSize / 2 - Top);
        }
    }

    // Appelée après une amélioration : les textes calculés doivent être relus par la vue
    public void NotifyStatsChanged()
    {
        OnPropertyChanged(nameof(LevelText));
        OnPropertyChanged(nameof(CanUpgrade));
        OnPropertyChanged(nameof(UpgradeText));
        OnPropertyChanged(nameof(SellText));
    }
}
