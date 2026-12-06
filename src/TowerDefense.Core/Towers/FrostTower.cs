using TowerDefense.Core.Enemies;
using TowerDefense.Core.Maps;

namespace TowerDefense.Core.Towers;

public class FrostTower : Tower
{
    public const double SlowFactor = 0.5;     // 50 % de la vitesse
    public const double SlowDuration = 2.5;   // secondes

    public FrostTower(GridPosition position, TowerType type) : base(position, type) { }

    // Le Frost ne fait pas de dégâts : il ralentit
    protected override void Hit(Enemy target, IEnumerable<Enemy> Enemies)
    {
        target.ApplySlow(SlowFactor, SlowDuration);
    }
}