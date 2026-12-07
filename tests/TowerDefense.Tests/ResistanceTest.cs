using TowerDefense.Core;
using TowerDefense.Core.Enemies;
using TowerDefense.Core.Maps;
using TowerDefense.Core.Towers;
using TowerDefense.Core.Waves;

namespace TowerDefense.Tests;

public class ResistanceTests
{
    private static readonly GridPosition[] Path =
        { new(0, 0), new(0, 1), new(0, 2), new(0, 3), new(0, 4), new(0, 5) };

    [Fact]
    public void Tank_IsHalfAsSlowed()
    {
        var tank = new Enemy(Path, EnemyType.Tank);
        var warrior = new Enemy(Path, EnemyType.Warrior);

        tank.ApplySlow(0.5, 2.5);
        warrior.ApplySlow(0.5, 2.5);

        Assert.Equal(EnemyType.Tank.Speed * 0.75, tank.CurrentSpeed, 6);       // 75 % de sa vitesse
        Assert.Equal(EnemyType.Warrior.Speed * 0.5, warrior.CurrentSpeed, 6);  // 50 %
    }

    [Fact]
    public void Drake_DoesNotBurn()
    {
        var drake = new Enemy(Path, EnemyType.Drake);
        var warrior = new Enemy(Path, EnemyType.Warrior);
        var zone = new BurningZone(new Position(0, 0));

        zone.Update(1.0, new[] { drake, warrior });

        Assert.Equal(EnemyType.Drake.Health, drake.Health);                  // intact
        Assert.Equal(EnemyType.Warrior.Health - 15, warrior.Health);         // brûlé
    }

    [Fact]
    public void Drake_FliesOverTheQueue()
    {
        var game = new Game(MapLoader.FromLines(new[] { "S#####B" }), baseHealth: 100);
        Enemy tank = game.SpawnEnemy(EnemyType.Tank);
        game.Update(1.0);                          // le Tank part devant
        Enemy drake = game.SpawnEnemy(EnemyType.Drake);

        for (int i = 0; i < 30; i++)
            game.Update(0.1);                      // 3 secondes

        Assert.True(drake.Progress > tank.Progress);   // il l'a dépassé par les airs
    }

    [Fact]
    public void SpawnOrder_FlyingComeLast()
    {
        var wave = new Wave(new[]
        {
            new WaveGroup(EnemyType.Drake, 1),
            new WaveGroup(EnemyType.Warrior, 1),
            new WaveGroup(EnemyType.Tank, 1),
        }, HealthPercent: 100);

        Assert.Equal(new[] { EnemyType.Tank, EnemyType.Warrior, EnemyType.Drake }, wave.SpawnOrder().ToList());
    }
}
