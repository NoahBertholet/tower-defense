using System.Reflection;
using TowerDefense.Core;
using TowerDefense.Core.Enemies;
using TowerDefense.Core.Maps;

namespace TowerDefense.Tests;

public class EnemyTests
{
    private static readonly GridPosition[] StraightPath = { new(0, 0), new(0, 1), new(0, 2) };

    [Fact]
    public void Update_MovesEnemyBySpeedTimesDelta()
    {
        var enemy = new Enemy(StraightPath, speed: 1.0);

        enemy.Update(0.5);   // 1 case/s pendant 0,5 s = 0,5 case

        Assert.Equal(new Position(0.5, 0), enemy.Position);
    }

    [Fact]
    public void Enemy_ReachesBase_AfterEnoughTime()
    {
        var enemy = new Enemy(StraightPath, speed: 1.0);

        enemy.Update(1.0);                   // 1 case parcourue sur 2
        Assert.False(enemy.HasReachedBase);  // pas encore arrivé

        enemy.Update(1.0);                   // 2 cases parcourues au total
        Assert.True(enemy.HasReachedBase);   // arrivé
    }

    [Fact]
    public void Game_LosesHealth_WhenEnemyReachesBase()
    {
        Map map = MapLoader.FromLines(new[] { "S#B" });
        var game = new Game(map, baseHealth: 10);
        game.SpawnEnemy(speed: 1.0);

        game.Update(2);

        Assert.Equal(9, game.BaseHealth);
        Assert.Empty(game.Enemies);
    }
}