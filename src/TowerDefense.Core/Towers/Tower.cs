using TowerDefense.Core.Enemies;
using TowerDefense.Core.Maps;
using TowerDefense.Core.Towers.Targeting;

namespace TowerDefense.Core.Towers;

public class Tower
{
    private double _cooldownTimer;   // temps restant avant de pouvoir tirer à nouveau

    private readonly int _baseDamage;      // dégâts au niveau 1
    private readonly double _baseRange;    // portée au niveau 1
    public Tower(GridPosition position, int damage, double range, double cooldown)
    {
        Position = position;
        _baseDamage = damage;
        _baseRange = range;
        Cooldown = cooldown;
    }

    public const int MaxLevel = 3;
    public int Level { get; private set; } = 1;

    // Construit une tour à partir d'un modèle (archer, canon...)
    public Tower(GridPosition position, TowerType type)
        : this(position, type.Damage, type.Range, type.Cooldown)
    {
        TotalSpent = type.Cost;
        Type = type;
    }

    public TowerType? Type { get; }    // null pour le canon de la base

    public GridPosition Position { get; }

    public int Damage => _baseDamage + _baseDamage * (Level - 1) / 2;   // +50 % par niveau
    public double Range => _baseRange + 0.5 * (Level - 1);

    public int TotalSpent { get; private set; }

    public bool CanUpgrade => Type is not null && Level < MaxLevel;
    public int UpgradeCost => Type is null ? 0 : Type.Cost * Level;
    public int SellValue => TotalSpent * 3 / 4;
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
    internal void Upgrade()
    {
        TotalSpent += UpgradeCost;
        Level++;
    }
}
