using TowerDefense.Core.Enemies;
using TowerDefense.Core.Maps;
using TowerDefense.Core.Towers.Targeting;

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

    // Construit une tour à partir d'un modèle (archer, canon...)
    public Tower(GridPosition position, TowerType type)
        : this(position, type.Damage, type.Range, type.Cooldown)
    {
        Type = type;
    }

    public TowerType? Type { get; }    // null pour le canon de la base

    public GridPosition Position { get; }
    public int Damage { get; }         // dégâts de base par tir
    public double Range { get; }       // portée, en cases
    public double Cooldown { get; }    // secondes entre deux tirs

    // Multiplicateurs pour le godmode (1 = normal)
    public double DamageMultiplier { get; set; } = 1.0;
    public double FireRateMultiplier { get; set; } = 1.0;

    // Pour l'affichage : dernière cible touchée et temps écoulé depuis ce tir
    public Enemy? LastTarget { get; private set; }
    public double TimeSinceLastShot { get; private set; } = double.MaxValue;

    public int EffectiveDamage => (int)Math.Round(Damage * DamageMultiplier);
    public double EffectiveCooldown => Cooldown / FireRateMultiplier;

    public bool IsInRange(Enemy enemy)
    {
        return DistanceSquaredTo(enemy) <= Range * Range;
    }

    // Tire sur l'ennemi selon sa stratégie si le cooldown est écoulé.
    // Renvoie l'ennemi touché, ou null si la tour n'a pas tiré.
    public virtual Enemy? Update(double deltaSeconds, IEnumerable<Enemy> enemies)
    {
        TimeSinceLastShot += deltaSeconds;

        // Le timer descend même sans ennemi : une tour rechargée tire dès qu'un ennemi entre à portée
        _cooldownTimer = Math.Max(0, _cooldownTimer - deltaSeconds);
        if (_cooldownTimer > 0) return null;

        var candidates = enemies.Where(e => !e.IsDead && IsInRange(e));
        Enemy? target = Targeting.ChooseTarget(this, candidates);

        if (target is null) return null;

        Hit(target, enemies);
        _cooldownTimer = EffectiveCooldown;
        LastTarget = target;
        TimeSinceLastShot = 0;
        return target;
    }
    protected virtual void Hit(Enemy target, IEnumerable<Enemy> enemies)
    {
        target.TakeDamage(EffectiveDamage);
    }

    public ITargetingStrategy Targeting { get; set; } = TargetingStrategies.First;

    public double DistanceSquaredTo(Enemy enemy)
    {
        double dx = enemy.Position.X - Position.Column;
        double dy = enemy.Position.Y - Position.Row;
        return dx * dx + dy * dy;
    }

}
