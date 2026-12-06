using TowerDefense.Core;
using TowerDefense.Core.Enemies;
using TowerDefense.Core.Maps;
using TowerDefense.Core.Towers;

namespace TowerDefense.Tests;

public class SpecialTowerTests
{
    private static readonly GridPosition[] StraightPath = { new(0, 0), new(0, 1), new(0, 2) };
    private static readonly GridPosition[] FarPath = { new(5, 5), new(5, 6), new(5, 7) };

    private static Enemy NewEnemy(GridPosition[] path, int health = 100) =>
        new Enemy(path, speed: 1.0, health, damage: 1, attackCooldown: 1.0);

    [Fact]
    public void Factory_BuildsTheRightSubclass()
    {
        Assert.IsType<FrostTower>(TowerType.Frost.Build(new GridPosition(1, 0)));
        Assert.IsType<MortarTower>(TowerType.Mortier.Build(new GridPosition(1, 0)));
        Assert.IsType<Tower>(TowerType.Archer.Build(new GridPosition(1, 0)));
    }

    [Fact]
    public void Frost_SlowsEnemy_WithoutDamage()
    {
        var enemy = NewEnemy(StraightPath);
        Tower frost = TowerType.Frost.Build(new GridPosition(1, 0));

        frost.Update(0.01, new[] { enemy });   // tir : ralentissement
        enemy.Update(0.5);                     // 0,5 s à 50 % de vitesse

        Assert.True(enemy.IsSlowed);
        Assert.Equal(0.25, enemy.Progress, 3);
        Assert.Equal(100, enemy.Health);
    }

    [Fact]
    public void Mortar_DamagesAllEnemiesInRadius_AndLeavesZone()
    {
        var near1 = NewEnemy(StraightPath);
        var near2 = NewEnemy(StraightPath);
        var far = NewEnemy(FarPath);
        var mortar = Assert.IsType<MortarTower>(TowerType.Mortier.Build(new GridPosition(1, 0)));

        mortar.Update(0.01, new[] { near1, near2, far });

        Assert.Equal(70, near1.Health);
        Assert.Equal(70, near2.Health);
        Assert.Equal(100, far.Health);
        Assert.Single(mortar.Zones);
    }

    [Fact]
    public void BurningZone_Deals15PerSecond_For3Seconds()
    {
        var enemy = NewEnemy(StraightPath);
        var zone = new BurningZone(new Position(0, 0));

        zone.Update(1.0, new[] { enemy });
        zone.Update(1.0, new[] { enemy });
        zone.Update(1.0, new[] { enemy });
        zone.Update(1.0, new[] { enemy });     // la zone est déjà finie : plus de dégâts

        Assert.Equal(100 - 45, enemy.Health);
        Assert.True(zone.IsOver);
    }
}
