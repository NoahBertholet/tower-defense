using TowerDefense.Core.Enemies;
using TowerDefense.Core.Maps;
using TowerDefense.Core.Towers;
using TowerDefense.Core.Towers.Targeting;

namespace TowerDefense.Tests;

public class TargetingTests
{
    private static readonly GridPosition[] Path =
        { new(0, 0), new(0, 1), new(0, 2), new(0, 3), new(0, 4), new(0, 5) };

    // Tour en (ligne 1, colonne 0), grande portée : tout le monde est à portée
    private readonly Tower _tower = new(new GridPosition(1, 0), damage: 5, range: 10, cooldown: 1);

    private readonly Enemy _advanced = new(Path, 1.0, 100, 1, 1.0);  // le plus avancé
    private readonly Enemy _nearest = new(Path, 1.0, 100, 1, 1.0);   // reste au départ : le plus proche
    private readonly Enemy _weak = new(Path, 1.0, 20, 1, 1.0);       // le moins de PV

    public TargetingTests()
    {
        _advanced.Update(2.0);   // avance de 2 cases
        _weak.Update(1.0);       // avance d'1 case
    }

    private Enemy[] All => new[] { _advanced, _nearest, _weak };

    [Fact]
    public void First_ChoosesMostAdvanced() =>
        Assert.Same(_advanced, new FirstStrategy().ChooseTarget(_tower, All));

    [Fact]
    public void Nearest_ChoosesClosestToTower() =>
        Assert.Same(_nearest, new NearestStrategy().ChooseTarget(_tower, All));

    [Fact]
    public void Weakest_ChoosesLowestHealth() =>
        Assert.Same(_weak, new WeakestStrategy().ChooseTarget(_tower, All));

    [Fact]
    public void Tower_UsesItsStrategy_AndCanChangeIt()
    {
        _tower.Targeting = new WeakestStrategy();   // changement pendant la partie

        Enemy? hit = _tower.Update(0.1, All);

        Assert.Same(_weak, hit);
        Assert.Equal(15, _weak.Health);
    }
}