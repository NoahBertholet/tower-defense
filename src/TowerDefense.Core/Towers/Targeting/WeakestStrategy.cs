using TowerDefense.Core.Enemies;

namespace TowerDefense.Core.Towers.Targeting;

public class WeakestStrategy : ITargetingStrategy
{
    public string Name => "Faible";
    public Enemy? ChooseTarget(Tower tower, IEnumerable<Enemy> candidates) =>
        candidates.MinBy(e => e.Health);
}