using TowerDefense.Core;
using TowerDefense.Core.Enemies;
using TowerDefense.Core.Maps;
using TowerDefense.Core.Towers;

namespace TowerDefense.Tests;

public class TowerTests
{
    // Chemin de 3 cases : l'ennemi démarre en (ligne 0, colonne 0)
    private static readonly GridPosition[] StraightPath = { new(0, 0), new(0, 1), new(0, 2) };

    private static Enemy NewEnemy(int health = 10) =>
        new Enemy(StraightPath, speed: 1.0, health, damage: 1, attackCooldown: 1.0);

    [Fact]
    public void Tower_DamagesEnemyInRange()
    {
        var enemy = NewEnemy(health: 10);
        var tower = new Tower(new GridPosition(1, 0), damage: 3, range: 1.5, cooldown: 1.0);

        Enemy? hit = tower.Update(0.1, new[] { enemy });

        Assert.Same(enemy, hit);
        Assert.Equal(7, enemy.Health);
    }

    [Fact]
    public void Tower_IgnoresEnemyOutOfRange()
    {
        var enemy = NewEnemy(health: 10);
        var tower = new Tower(new GridPosition(5, 5), damage: 3, range: 1.5, cooldown: 1.0);

        Assert.Null(tower.Update(0.1, new[] { enemy }));
        Assert.Equal(10, enemy.Health);
    }

    [Fact]
    public void Tower_WaitsForCooldownBetweenShots()
    {
        var enemy = NewEnemy(health: 100);
        var tower = new Tower(new GridPosition(1, 0), damage: 1, range: 1.5, cooldown: 1.0);

        Assert.NotNull(tower.Update(0.1, new[] { enemy }));   // premier tir immédiat
        Assert.Null(tower.Update(0.5, new[] { enemy }));      // 0,5 s : en recharge
        Assert.NotNull(tower.Update(0.5, new[] { enemy }));   // 1 s : tire à nouveau
    }

    [Fact]
    public void Tower_TargetsMostAdvancedEnemy()
    {
        var behind = NewEnemy();
        var ahead = NewEnemy();
        ahead.Update(0.5);   // a parcouru 0,5 case
        var tower = new Tower(new GridPosition(1, 0), damage: 1, range: 2, cooldown: 1.0);

        Enemy? hit = tower.Update(0.1, new[] { behind, ahead });

        Assert.Same(ahead, hit);
    }

    [Fact]
    public void GodMode_MultipliesDamageAndFireRate()
    {
        var tower = new Tower(new GridPosition(0, 0), damage: 3, range: 1, cooldown: 1.0)
        {
            DamageMultiplier = 2,
            FireRateMultiplier = 4
        };

        Assert.Equal(6, tower.EffectiveDamage);
        Assert.Equal(0.25, tower.EffectiveCooldown);
    }

    [Fact]
    public void Game_PlaceTower_OnlyOnFreeBuildableCell()
    {
        Map map = MapLoader.FromLines(new[] { "S#B", "..." });
        var game = new Game(map, baseHealth: 10);

        Assert.NotNull(game.PlaceTower(new GridPosition(1, 0), damage: 1, range: 1, cooldown: 1));
        Assert.Null(game.PlaceTower(new GridPosition(1, 0), damage: 1, range: 1, cooldown: 1)); // déjà occupée
        Assert.Null(game.PlaceTower(new GridPosition(0, 1), damage: 1, range: 1, cooldown: 1)); // chemin
        Assert.Single(game.Towers);
    }

    [Fact]
    public void Game_BaseCannon_KillsEnemyInFrontOfBase()
    {
        Map map = MapLoader.FromLines(new[] { "S##B" });
        var game = new Game(map, baseHealth: 10);
        game.InstallBaseCannon(damage: 5, range: 1.5, cooldown: 1.0);
        game.SpawnEnemy(speed: 1.0, health: 5, damage: 2, attackCooldown: 1.0);

        game.Update(2);   // l'ennemi arrive devant la base et le canon tire

        Assert.Empty(game.Enemies);
        Assert.Equal(10, game.BaseHealth);
    }

    [Fact]
    public void Game_InstallBaseCannon_Twice_Throws()
    {
        Map map = MapLoader.FromLines(new[] { "S#B" });
        var game = new Game(map, baseHealth: 10);
        game.InstallBaseCannon(damage: 1, range: 1, cooldown: 1);

        Assert.Throws<InvalidOperationException>(() => game.InstallBaseCannon(damage: 1, range: 1, cooldown: 1));
    }

    [Fact]
    public void Game_SetGodMode_AppliesToExistingAndNewTowers()
    {
        Map map = MapLoader.FromLines(new[] { "S#B", "..." });
        var game = new Game(map, baseHealth: 10);
        Tower before = game.PlaceTower(new GridPosition(1, 0), damage: 2, range: 1, cooldown: 1)!;

        game.SetGodMode(damageMultiplier: 10, fireRateMultiplier: 2);
        Tower after = game.PlaceTower(new GridPosition(1, 1), damage: 2, range: 1, cooldown: 1)!;

        Assert.Equal(20, before.EffectiveDamage);
        Assert.Equal(20, after.EffectiveDamage);
        Assert.Equal(0.5, after.EffectiveCooldown);
    }
}
