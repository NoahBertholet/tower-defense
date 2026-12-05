using TowerDefense.Core;
using TowerDefense.Core.Enemies;
using TowerDefense.Core.Maps;

namespace TowerDefense.Tests;

public class EnemyTests
{
    // Chemin de 3 cases : spawn (0,0), case (0,1), base (0,2)
    private static readonly GridPosition[] StraightPath = { new(0, 0), new(0, 1), new(0, 2) };

    private static Enemy NewEnemy(double speed = 1.0, int health = 10) =>
        new Enemy(StraightPath, speed, health, damage: 2, attackCooldown: 1.0);

    [Fact]
    public void Update_MovesEnemyBySpeedTimesDelta()
    {
        var enemy = NewEnemy(speed: 1.0);

        enemy.Update(0.5);   // 1 case/s pendant 0,5 s = 0,5 case

        Assert.Equal(new Position(0.5, 0), enemy.Position);
    }

    [Fact]
    public void Enemy_StopsOnCellBeforeBase()
    {
        var enemy = NewEnemy(speed: 1.0);

        enemy.Update(1.0);                   // arrive sur la case (0,1), juste avant la base
        Assert.True(enemy.IsAtBase);

        enemy.Update(5.0);                   // ne bouge plus
        Assert.Equal(new Position(1, 0), enemy.Position);
    }

    [Fact]
    public void TakeDamage_HealthNeverGoesBelowZero()
    {
        var enemy = NewEnemy(health: 10);

        enemy.TakeDamage(15);

        Assert.Equal(0, enemy.Health);
        Assert.True(enemy.IsDead);
    }

    [Fact]
    public void TryAttack_HitsOnlyOncePerCooldown()
    {
        var enemy = NewEnemy(speed: 1.0);
        enemy.Update(1.0);                   // arrivé devant la base

        Assert.False(enemy.TryAttack(0.5));  // 0,5 s : pas encore
        Assert.True(enemy.TryAttack(0.5));   // 1 s : il frappe
        Assert.False(enemy.TryAttack(0.5));  // le timer est reparti de 0
    }

    [Fact]
    public void TryAttack_ReturnsFalse_WhenNotAtBase()
    {
        var enemy = NewEnemy();

        Assert.False(enemy.TryAttack(10));
    }

    [Fact]
    public void Game_LosesHealth_WhenEnemyAttacksBase()
    {
        Map map = MapLoader.FromLines(new[] { "S##B" });
        var game = new Game(map, baseHealth: 10);
        game.SpawnEnemy(speed: 1.0, health: 5, damage: 2, attackCooldown: 1.0);

        game.Update(2);   // l'ennemi arrive devant la base
        game.Update(1);   // premier coup

        Assert.Equal(8, game.BaseHealth);
        Assert.Single(game.Enemies);   // il reste là et continue de taper
    }

    [Fact]
    public void Game_RemovesDeadEnemies()
    {
        Map map = MapLoader.FromLines(new[] { "S##B" });
        var game = new Game(map, baseHealth: 10);
        Enemy enemy = game.SpawnEnemy(speed: 1.0, health: 5, damage: 2, attackCooldown: 1.0);

        enemy.TakeDamage(5);
        game.Update(0.1);

        Assert.Empty(game.Enemies);
    }
}
