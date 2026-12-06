using TowerDefense.Core;
using TowerDefense.Core.Enemies;
using TowerDefense.Core.Maps;
using TowerDefense.Core.Towers;

namespace TowerDefense.Tests;

public class TowerStockTests
{
    private static Game NewGame() =>
        new Game(MapLoader.FromLines(new[] { "S#B", "..." }), baseHealth: 10);

    [Fact]
    public void BuildTower_UsesStock()
    {
        Game game = NewGame();
        game.AddToStock(TowerType.Archer, 2);

        Tower? tower = game.BuildTower(new GridPosition(1, 0), TowerType.Archer);

        Assert.NotNull(tower);
        Assert.Equal(TowerType.Archer, tower.Type);
        Assert.Equal(1, game.StockOf(TowerType.Archer));
    }

    [Fact]
    public void BuildTower_Fails_WhenStockIsEmpty()
    {
        Game game = NewGame();

        Assert.Null(game.BuildTower(new GridPosition(1, 0), TowerType.Frost));
        Assert.Empty(game.Towers);
    }

    [Fact]
    public void BuildTower_DoesNotUseStock_OnInvalidCell()
    {
        Game game = NewGame();
        game.AddToStock(TowerType.Archer, 1);

        Assert.Null(game.BuildTower(new GridPosition(0, 1), TowerType.Archer));   // chemin
        Assert.Equal(1, game.StockOf(TowerType.Archer));
    }

    [Fact]
    public void Tower_FiresAsSoonAsEnemyEntersRange()
    {
        GridPosition[] path = { new(0, 0), new(0, 1), new(0, 2), new(0, 3), new(0, 4) };
        var enemy = new Enemy(path, speed: 1.0, health: 100, damage: 1, attackCooldown: 1.0);
        var tower = new Tower(new GridPosition(1, 3), damage: 1, range: 1.5, cooldown: 1.0);

        // Pendant 1,5 s l'ennemi est hors de portée : la tour ne tire pas mais reste rechargée
        for (int i = 0; i < 15; i++)
        {
            enemy.Update(0.1);
            Assert.Null(tower.Update(0.1, new[] { enemy }));
        }

        // Dès qu'il arrive à portée, elle tire tout de suite, sans attendre un cooldown
        enemy.Update(0.5);
        Assert.Same(enemy, tower.Update(0.1, new[] { enemy }));
        Assert.Same(enemy, tower.LastTarget);
        Assert.Equal(0, tower.TimeSinceLastShot);
    }
}
