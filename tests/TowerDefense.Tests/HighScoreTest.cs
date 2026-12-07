using TowerDefense.Core;
using TowerDefense.Core.Enemies;
using TowerDefense.Core.Maps;
using TowerDefense.Core.Scores;
using TowerDefense.Core.Towers;
using TowerDefense.Core.Waves;

namespace TowerDefense.Tests;

public class HighScoreTests
{
    private static HighScore Score(int waves, int kills, int seconds, int gold, bool won = false) =>
        new("Test", waves, kills, seconds, gold, won, DateTime.Now);

    // Faux stockage en mémoire : pas de fichier pendant les tests (merci l'interface !)
    private class MemoryRepository : IHighScoreRepository
    {
        public List<HighScore> Saved = new();
        public IReadOnlyList<HighScore> Load() => Saved;
        public void Save(IReadOnlyList<HighScore> scores) => Saved = scores.ToList();
    }

    [Fact]
    public void Ranking_FollowsTheFourCriteria()
    {
        var moreWaves = Score(5, 10, 100, 500);
        var moreKills = Score(4, 50, 100, 500);
        var longerAlive = Score(4, 20, 300, 500);
        var cheaper = Score(4, 20, 200, 100);
        var expensive = Score(4, 20, 200, 300);

        var list = new List<HighScore> { expensive, cheaper, longerAlive, moreKills, moreWaves };
        list.Sort();

        Assert.Equal(new[] { moreWaves, moreKills, longerAlive, cheaper, expensive }, list);
    }

    [Fact]
    public void BetweenTwoWinners_GoldDecides_NotTime()
    {
        var fastButExpensive = Score(10, 229, 400, 600, won: true);
        var slowButCheap = Score(10, 229, 460, 450, won: true);

        Assert.True(slowButCheap.CompareTo(fastButExpensive) < 0);   // le moins cher gagne
    }

    [Fact]
    public void Table_KeepsTenBest_AndSaves()
    {
        var repo = new MemoryRepository();
        var table = new HighScoreTable(repo);

        for (int kills = 1; kills <= 12; kills++)
            table.Add(Score(1, kills, 60, 100));

        Assert.Equal(HighScoreTable.MaxEntries, table.Scores.Count);
        Assert.Equal(12, table.Scores[0].Kills);                     // le meilleur en premier
        Assert.Equal(10, repo.Saved.Count);                          // sauvegardé
        Assert.Equal(0, table.Add(Score(0, 0, 1, 999)));             // trop faible : hors du top
    }

    [Fact]
    public void JsonRepository_SavesAndLoadsAgain()
    {
        string path = Path.Combine(Path.GetTempPath(), $"scores-{Guid.NewGuid()}.json");
        try
        {
            var original = Score(3, 42, 125, 210);
            new JsonHighScoreRepository(path).Save(new[] { original });

            var loaded = new JsonHighScoreRepository(path).Load();

            Assert.Equal(original, Assert.Single(loaded));   // record : comparé par valeur
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Game_CountsStats_AndBlocksSellingAfterVictory()
    {
        var wave = new Wave(new[] { new WaveGroup(EnemyType.Warrior, 1) }, 100);
        var game = new Game(MapLoader.FromLines(new[] { "S##B", "...." }), baseHealth: 10,
                            startingGold: 100, waves: new[] { wave });
        Tower tower = game.BuildTower(new GridPosition(1, 1), TowerType.Archer)!;

        game.Start();
        game.Update(0.01);                    // le Warrior apparaît
        game.Enemies[0].TakeDamage(1000);     // on le tue
        game.Update(0.01);                    // il disparaît
        game.Update(0.01);                    // vague terminée : victoire

        Assert.Equal(GameState.Won, game.State);
        Assert.Equal(1, game.WavesWon);
        Assert.Equal(1, game.Kills);
        Assert.Equal(TowerType.Archer.Cost, game.GoldSpent);
        Assert.False(game.SellTower(tower));  // pas de revente après la victoire
    }
}
