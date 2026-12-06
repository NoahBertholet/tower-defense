using TowerDefense.Core.Enemies;
using TowerDefense.Core.Maps;

namespace TowerDefense.Core.Towers;

public class MortarTower : Tower
{
    private readonly List<BurningZone> _zones = new();

    public MortarTower(GridPosition position, TowerType type) : base(position, type) { }

    public IReadOnlyList<BurningZone> Zones => _zones;

    // On fait brûler les zones, puis la tour tire normalement (base.Update)
    public override Enemy? Update(double deltaSeconds, IEnumerable<Enemy> enemies)
    {
        foreach (BurningZone zone in _zones)
            zone.Update(deltaSeconds, enemies);
        _zones.RemoveAll(z => z.IsOver);

        return base.Update(deltaSeconds, enemies);
    }

    // Impact : dégâts à tous les ennemis dans la zone, puis la zone reste au sol
    protected override void Hit(Enemy target, IEnumerable<Enemy> enemies)
    {
        var zone = new BurningZone(target.Position);
        foreach (Enemy enemy in enemies)
            if (zone.Contains(enemy))
                enemy.TakeDamage(EffectiveDamage);
        _zones.Add(zone);
    }
}