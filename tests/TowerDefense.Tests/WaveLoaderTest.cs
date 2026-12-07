using TowerDefense.Core.Enemies;
using TowerDefense.Core.Waves;

namespace TowerDefense.Tests;

public class WaveLoaderTests
{
    [Fact]
    public void FromLines_ReadsWaves_AndIgnoresComments()
    {
        var waves = WaveLoader.FromLines(new[]
        {
            "# commentaire",
            "",
            "60   Warrior:6",
            "180  Warrior:10 Archer:4 Tank:1",
        });

        Assert.Equal(2, waves.Count);
        Assert.Equal(60, waves[0].HealthPercent);
        Assert.Equal(6, waves[0].EnemyCount);
        Assert.Equal(180, waves[1].HealthPercent);
        Assert.Equal(15, waves[1].EnemyCount);
        Assert.Contains(waves[1].Groups, g => g.Type == EnemyType.Tank && g.Count == 1);
    }

    [Theory]
    [InlineData("abc Warrior:1")]      // pourcentage invalide
    [InlineData("100 Dragon:1")]       // ennemi inconnu
    [InlineData("100 Warrior:zero")]   // nombre invalide
    [InlineData("100")]                // aucun ennemi
    public void FromLines_RejectsBadLines(string line)
    {
        Assert.Throws<FormatException>(() => WaveLoader.FromLines(new[] { line }));
    }

    [Fact]
    public void FromLines_RejectsEmptyFile()
    {
        Assert.Throws<FormatException>(() => WaveLoader.FromLines(new[] { "# rien" }));
    }
}
