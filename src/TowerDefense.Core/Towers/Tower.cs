using TowerDefense.Core.Enemies;
using TowerDefense.Core.Maps;

namespace TowerDefense.Core.Towers;

public class Tower
{
    private double _cooldownTimer;   // temps restant avant de pouvoir tirer à nouveau

    public Tower(GridPosition position, int damage, double range, double cooldown)
    {
        Position = position;
        Damage = damage;
        Range = range;
        Cooldown = cooldown;
    }

    public GridPosition Position { get; }
    public int Damage { get; }         // dégâts de base par tir
    public double Range { get; }       // portée, en cases
    public double Cooldown { get; }    // secondes entre deux tirs

    // Multiplicateurs pour le godmode (1 = normal)
    public double DamageMultiplier { get; set; } = 1.0;
    public double FireRateMultiplier { get; set; } = 1.0;

    public int EffectiveDamage => (int)Math.Round(Damage * DamageMultiplier);
    public double EffectiveCooldown => Cooldown / FireRateMultiplier;

    public bool IsInRange(Enemy enemy)
    {
        // Position de l'ennemi : X = colonne, Y = ligne
        double dx = enemy.Position.X - Position.Column;
        double dy = enemy.Position.Y - Position.Row;
        return dx * dx + dy * dy <= Range * Range;
    }

    // Tire sur l'ennemi le plus avancé à portée si le cooldown est écoulé.
    // Renvoie l'ennemi touché, ou null si la tour n'a pas tiré.
    public Enemy? Update(double deltaSeconds, IEnumerable<Enemy> enemies)
    {
        _cooldownTimer = Math.Max(0, _cooldownTimer - deltaSeconds);
        if (_cooldownTimer > 0) return null;

        Enemy? target = enemies
            .Where(e => !e.IsDead && IsInRange(e))
            .MaxBy(e => e.Progress);

        if (target is null) return null;

        target.TakeDamage(EffectiveDamage);
        _cooldownTimer = EffectiveCooldown;
        return target;
    }
}
