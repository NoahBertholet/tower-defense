using TowerDefense.Core;
using TowerDefense.Core.Enemies;
using TowerDefense.Core.Maps;
using TowerDefense.Core.Powers;
using TowerDefense.Core.Towers;
using TowerDefense.Core.Waves;

namespace TowerDefense.Tests;

public class GodModeTest
{
    // Chemin sur la ligne 0, cases constructibles sur la ligne 1
    private static Game NewStartedGame()
    {
        Map map = MapLoader.FromLines(new[] { "S#####B", "......." });
        var waves = new[] { new Wave(new[] { new WaveGroup(EnemyType.Warrior, 1) }, HealthPercent: 100) };
        var game = new Game(map, baseHealth: 1000, waves: waves);
        game.Start();
        return game;
    }

    // Portée minuscule : ces tours ne tirent jamais, on ne regarde que les multiplicateurs
    private static Tower PlaceTower(Game game, int column) =>
        game.PlaceTower(new GridPosition(1, column), damage: 10, range: 0.1, cooldown: 1.0)!;

    [Fact]
    public void GodMode_NotAvailableBeforeStart()
    {
        Map map = MapLoader.FromLines(new[] { "S#B" });
        var game = new Game(map, baseHealth: 10);

        Assert.False(game.CanUseGodMode);
        Assert.False(game.ActivateGodMode(new Position(0, 0)));
    }

    [Fact]
    public void GodMode_BoostsOnlyTowersInsideZone()
    {
        Game game = NewStartedGame();
        Tower inside = PlaceTower(game, column: 1);
        Tower outside = PlaceTower(game, column: 6);

        Assert.True(game.ActivateGodMode(new Position(1, 1)));   // centre sur la tour « inside »

        Assert.Equal(GodModeZone.DamageMultiplier, inside.DamageMultiplier);
        Assert.Equal(GodModeZone.FireRateMultiplier, inside.FireRateMultiplier);
        Assert.Equal(20, inside.EffectiveDamage);
        Assert.Equal(1.0, outside.DamageMultiplier);
    }

    [Fact]
    public void GodMode_EndsAfterDuration()
    {
        Game game = NewStartedGame();
        Tower tower = PlaceTower(game, column: 1);
        game.ActivateGodMode(new Position(1, 1));

        game.Update(GodModeZone.Duration);

        Assert.Null(game.GodMode);
        Assert.Equal(1.0, tower.DamageMultiplier);
        Assert.Equal(10, tower.EffectiveDamage);
    }

    [Fact]
    public void GodMode_OnlyOncePerGame()
    {
        Game game = NewStartedGame();
        Assert.True(game.ActivateGodMode(new Position(1, 1)));

        Assert.True(game.GodModeUsed);
        Assert.False(game.CanUseGodMode);
        Assert.False(game.ActivateGodMode(new Position(3, 1)));   // déjà utilisé

        game.Update(100);   // la zone est finie depuis longtemps

        Assert.Null(game.GodMode);
        Assert.False(game.CanUseGodMode);                          // toujours pas réutilisable
        Assert.False(game.ActivateGodMode(new Position(3, 1)));
    }
}
