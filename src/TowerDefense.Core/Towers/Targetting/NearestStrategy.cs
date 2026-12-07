using TowerDefense.Core.Enemies;

namespace TowerDefense.Core.Towers.Targeting;

public class NearStrategy : ITargetingStrategy
{
    public string Name => "proche";
    public Enemy? ChooseTarget(Tower tower, IEnumerable<Enemy> candidates) =>
        candidates.MinBy(e => tower.DistanceSquaredTo((e)));
}