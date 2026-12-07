using TowerDefense.Core.Enemies;

namespace TowerDefense.Core.Towers.Targeting;

public class FirstStrategy : ITargetingStrategy
{
    public string Name => "Premier";
    public Enemy? ChooseTarget(Tower tower, IEnumerable<Enemy> candidates) =>
        candidates.MaxBy(e => e.Progress);
}