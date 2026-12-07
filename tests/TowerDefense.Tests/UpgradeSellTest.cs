using TowerDefense.Core;
using TowerDefense.Core.Maps;
using TowerDefense.Core.Towers;

namespace TowerDefense.Tests;

public class UpgradeSellTests
{
    private static readonly GridPosition Cell = new(1, 0);

    private static Game NewGame(int gold) =>
        new Game(MapLoader.FromLines(new[] { "S#B", "..." }), baseHealth: 10, startingGold: gold);

    [Fact]
    public void Upgrade_PaysAndImprovesTower()
    {
        Game game = NewGame(200);
        Tower tower = game.BuildTower(Cell, TowerType.Archer)!;   // 200 - 50 = 150

        Assert.True(game.UpgradeTower(tower));                      // 150 - 50 = 100

        Assert.Equal(100, game.Gold);
        Assert.Equal(2, tower.Level);
        Assert.Equal(15, tower.Damage);    // 10 + 50 %
        Assert.Equal(2.5, tower.Range);    // 2.0 + 0.5
    }

    [Fact]
    public void Upgrade_FailsWithoutEnoughGold()
    {
        Game game = NewGame(60);
        Tower tower = game.BuildTower(Cell, TowerType.Archer)!;   // reste 10

        Assert.False(game.UpgradeTower(tower));
        Assert.Equal(1, tower.Level);
        Assert.Equal(10, game.Gold);
    }

    [Fact]
    public void Upgrade_StopsAtMaxLevel()
    {
        Game game = NewGame(1000);
        Tower tower = game.BuildTower(Cell, TowerType.Archer)!;
        game.UpgradeTower(tower);   // niveau 2 (50 or)
        game.UpgradeTower(tower);   // niveau 3 (100 or)

        Assert.Equal(Tower.MaxLevel, tower.Level);
        Assert.False(tower.CanUpgrade);
        Assert.False(game.UpgradeTower(tower));
    }

    [Fact]
    public void Sell_Returns75Percent_AndFreesTheCell()
    {
        Game game = NewGame(200);
        Tower tower = game.BuildTower(Cell, TowerType.Archer)!;   // 150
        game.UpgradeTower(tower);                                  // 100, dépensé : 100

        Assert.True(game.SellTower(tower));

        Assert.Equal(100 + 75, game.Gold);
        Assert.DoesNotContain(tower, game.Towers);
        Assert.True(game.CanPlaceTower(Cell));
        Assert.False(game.SellTower(tower));   // on ne vend pas deux fois
    }

    [Fact]
    public void BaseCannon_CannotBeSoldOrUpgraded()
    {
        Game game = NewGame(1000);
        Tower cannon = game.InstallBaseCannon(damage: 20, range: 1.5, cooldown: 1.0);

        Assert.False(game.SellTower(cannon));
        Assert.False(game.UpgradeTower(cannon));
    }
}
