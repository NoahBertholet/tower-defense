using TowerDefense.Core;
using TowerDefense.Core.Enemies;
using TowerDefense.Core.Maps;
using TowerDefense.Core.Waves;

namespace TowerDefense.Tests;

public class WaveTests
{
    // Petite carte sans tour : S -> # -> # -> B
    // Une vague d'un seul Warrior à 100 % de PV
    private static Wave OneWarrior() => new(new[] { new WaveGroup(EnemyType.Warrior, 1) }, 100);

    private static Game NewGame(int baseHealth, params Wave[] waves) =>
        new Game(MapLoader.FromLines(new[] { "S##B" }), baseHealth, startingGold: 0, waves: waves);

    [Fact]
    public void SpawnOrder_StrongestFirst()
    {
        var wave = new Wave(new[]
        {
            new WaveGroup(EnemyType.Warrior, 2),
            new WaveGroup(EnemyType.Archer, 1),
            new WaveGroup(EnemyType.Tank, 1),
        }, HealthPercent: 100);

        var order = wave.SpawnOrder().ToList();

        // Tank (250 PV), puis Warrior (60), puis Archer (40)
        Assert.Equal(new[] { EnemyType.Tank, EnemyType.Warrior, EnemyType.Warrior, EnemyType.Archer }, order);
        Assert.Equal(4, wave.EnemyCount);
    }

    [Fact]
    public void NothingSpawns_BeforeStart()
    {
        Game game = NewGame(10, OneWarrior());

        game.Update(5);

        Assert.Equal(GameState.NotStarted, game.State);
        Assert.Empty(game.Enemies);
    }

    [Fact]
    public void Start_SpawnsFirstEnemyImmediately()
    {
        Game game = NewGame(10, OneWarrior());

        game.Start();
        game.Update(0.01);

        Assert.Equal(GameState.Playing, game.State);
        Assert.Equal(1, game.WaveNumber);
        Assert.Single(game.Enemies);
    }

    [Fact]
    public void ClearedWave_GivesBonus_ThenPause_ThenNextWave()
    {
        Game game = NewGame(10, OneWarrior(), OneWarrior());
        game.Start();
        game.Update(0.01);                       // le Warrior apparaît

        game.Enemies[0].TakeDamage(1000);        // on le tue
        game.Update(0.01);                       // il disparaît : récompense
        game.Update(0.01);                       // la vague est terminée : bonus

        Assert.Equal(EnemyType.Warrior.Reward + Game.WaveBonus, game.Gold);
        Assert.True(game.IsBetweenWaves);
        Assert.Equal(Game.PauseBetweenWaves, game.TimeBeforeNextWave);

        game.Update(Game.PauseBetweenWaves);     // fin des 15 s

        Assert.Equal(2, game.WaveNumber);
        Assert.False(game.IsBetweenWaves);
    }

    [Fact]
    public void LastWaveCleared_GameIsWon()
    {
        Game game = NewGame(10, OneWarrior());
        game.Start();
        game.Update(0.01);

        game.Enemies[0].TakeDamage(1000);
        game.Update(0.01);
        game.Update(0.01);

        Assert.Equal(GameState.Won, game.State);
    }

    [Fact]
    public void BaseDestroyed_GameIsLost()
    {
        Game game = NewGame(1, OneWarrior());
        game.Start();

        // Le Warrior avance jusqu'à la base puis la frappe (1 PV de dégât)
        for (int i = 0; i < 20 && game.State == GameState.Playing; i++)
            game.Update(0.5);

        Assert.Equal(0, game.BaseHealth);
        Assert.Equal(GameState.Lost, game.State);
    }
}
