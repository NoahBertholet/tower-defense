using TowerDefense.Core;
using TowerDefense.Core.Maps;

namespace TowerDefense.Tests;

public class QueueTests
{
    [Fact]
    public void FastEnemy_CannotOvertakeSlowOne()
    {
        var game = new Game(MapLoader.FromLines(new[] { "S#####B" }), baseHealth: 100);
        var slow = game.SpawnEnemy(speed: 0.5, health: 100, damage: 1, attackCooldown: 1.0);
        game.Update(1.0);                                    // le lent part devant (0,5 case)
        var fast = game.SpawnEnemy(speed: 2.0, health: 100, damage: 1, attackCooldown: 1.0);

        for (int i = 0; i < 30; i++)
            game.Update(0.1);                                // 3 secondes

        Assert.Equal(2.0, slow.Progress, 3);                 // 0,5 + 0,5 × 3
        Assert.Equal(slow.Progress - Game.MinGap, fast.Progress, 3);   // collé derrière
    }

    [Fact]
    public void AtTheBase_EveryoneCanGather()
    {
        var game = new Game(MapLoader.FromLines(new[] { "S##B" }), baseHealth: 100);
        game.SpawnEnemy(speed: 1.0, health: 100, damage: 1, attackCooldown: 1.0);
        game.SpawnEnemy(speed: 3.0, health: 100, damage: 1, attackCooldown: 1.0);

        for (int i = 0; i < 50; i++)
            game.Update(0.1);                                // 5 secondes

        Assert.Equal(2, game.EnemiesAtBase);
    }
}
