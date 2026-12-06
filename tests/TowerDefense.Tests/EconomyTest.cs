using TowerDefense.Core;
using TowerDefense.Core.Enemies;
using TowerDefense.Core.Maps;
using TowerDefense.Core.Towers;

namespace TowerDefense.Tests;

public class EconomyTests
{
    // Petite carte : chemin sur la ligne 0, cases constructibles sur la ligne 1
    private static Game NewGame(int startingGold) =>
        new Game(MapLoader.FromLines(new[] { "S#B", "..." }), baseHealth: 10, startingGold: startingGold);

    [Fact]
    public void Game_StartsWithStartingGold()
    {
        Game game = NewGame(startingGold: 100);

        Assert.Equal(100, game.Gold);
    }

    [Fact]
    public void BuildTower_PaysCost()
    {
        Game game = NewGame(startingGold: 100);

        Tower? tower = game.BuildTower(new GridPosition(1, 0), TowerType.Archer);

        Assert.NotNull(tower);
        Assert.Equal(100 - TowerType.Archer.Cost, game.Gold);
    }

    [Fact]
    public void BuildTower_Fails_WhenNotEnoughGold()
    {
        Game game = NewGame(startingGold: 30);

        Assert.Null(game.BuildTower(new GridPosition(1, 0), TowerType.Archer));
        Assert.Equal(30, game.Gold);
        Assert.Empty(game.Towers);
    }

    [Fact]
    public void BuildTower_DoesNotPay_OnInvalidCell()
    {
        Game game = NewGame(startingGold: 100);

        Assert.Null(game.BuildTower(new GridPosition(0, 1), TowerType.Archer));   // case du chemin
        Assert.Equal(100, game.Gold);
    }

    [Fact]
    public void KillingEnemy_GivesRewardOnce()
    {
        Game game = NewGame(startingGold: 0);
        Enemy enemy = game.SpawnEnemy(speed: 1.0, health: 5, damage: 1, attackCooldown: 1.0);   // récompense par défaut : 10

        enemy.TakeDamage(5);
        game.Update(0.1);
        game.Update(0.1);   // l'ennemi a été retiré : pas de double récompense

        Assert.Equal(10, game.Gold);
    }
}
