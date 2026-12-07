using TowerDefense.Core.Enemies;

namespace TowerDefense.Core.Towers.Targeting;

public class NearestStrategy : ITargetingStrategy
{
    public string Name => "Proche";
    public Enemy? ChooseTarget(Tower tower, IEnumerable<Enemy> candidates) =>
        candidates.MinBy(e => tower.DistanceSquaredTo((e)));
}