using TowerDefense.Core.Maps;

namespace TowerDefense.Core.Enemies;

public class Enemy
{
    // ───────────── Champs ─────────────

    private readonly IReadOnlyList<GridPosition> _path;
    private double _distance;          // nombre de cases parcourues depuis le spawn
    private double _attackTimer;       // temps écoulé depuis le dernier coup porté à la base
    private double _slowFactor = 1.0;  // 1 = vitesse normale
    private double _slowTimer;         // temps de ralentissement restant

    // ───────────── Constructeurs ─────────────

    public Enemy(IReadOnlyList<GridPosition> path, double speed, int health,
                 int damage, double attackCooldown, int reward = 10)
    {
        _path = path;
        Speed = speed;
        Health = health;
        MaxHealth = health;
        Damage = damage;
        AttackCooldown = attackCooldown;
        Reward = reward;
    }

    // Construit un ennemi à partir d'un modèle (warrior, tank...), avec un % de PV selon la vague
    public Enemy(IReadOnlyList<GridPosition> path, EnemyType type, int healthPercent = 100)
        : this(path, type.Speed, type.Health * healthPercent / 100, type.Damage, type.AttackCooldown, type.Reward)
    {
        Type = type;
    }

    // ───────────── Caractéristiques ─────────────

    public EnemyType? Type { get; }
    public double Speed { get; }            // en cases par seconde
    public int Damage { get; }              // dégâts infligés à la base par coup
    public double AttackCooldown { get; }   // secondes entre deux coups
    public int Reward { get; }

    // Résistances, lues dans le type (un ennemi sans type n'en a aucune)
    public bool IsFlying => Type?.IsFlying ?? false;
    public double SlowResistance => Type?.SlowResistance ?? 0.0;

    // ───────────── Vie ─────────────

    public int MaxHealth { get; }
    public int Health { get; private set; }
    public bool IsDead => Health <= 0;

    // ───────────── Ralentissement ─────────────

    public bool IsSlowed => _slowTimer > 0;
    public double CurrentSpeed => IsSlowed ? Speed * _slowFactor : Speed;

    // ───────────── Position sur le chemin ─────────────

    // Distance parcourue sur le chemin : sert aux tours pour viser l'ennemi le plus avancé
    public double Progress => _distance;

    // L'ennemi s'arrête sur la case juste avant la base (avant-dernière case du chemin)
    private int StopIndex => Math.Max(0, _path.Count - 2);
    public bool IsAtBase => _distance >= StopIndex;

    public Position Position
    {
        get
        {
            int index = (int)_distance;
            if (index >= _path.Count - 1)
                return new Position(_path[^1].Column, _path[^1].Row);

            double t = _distance - index;          // entre 0 et 1
            GridPosition from = _path[index];
            GridPosition to = _path[index + 1];

            return new Position(
                from.Column + (to.Column - from.Column) * t,
                from.Row + (to.Row - from.Row) * t);
        }
    }

    // ───────────── Méthodes ─────────────

    // maxDistance : l'ennemi ne peut pas aller plus loin (il est bloqué par celui de devant)
    public void Update(double deltaSeconds, double maxDistance = double.MaxValue)
    {
        _slowTimer = Math.Max(0, _slowTimer - deltaSeconds);
        if (IsAtBase) return;

        double next = Math.Min(_distance + CurrentSpeed * deltaSeconds, StopIndex);
        _distance = Math.Max(_distance, Math.Min(next, maxDistance));   // jamais en arrière
    }

    // Renvoie true quand l'ennemi frappe la base (une fois par cooldown)
    public bool TryAttack(double deltaSeconds)
    {
        if (!IsAtBase || IsDead) return false;

        _attackTimer += deltaSeconds;
        if (_attackTimer < AttackCooldown) return false;

        _attackTimer = 0;
        return true;
    }

    public void TakeDamage(int amount)
    {
        Health = Math.Max(0, Health - amount);
    }

    public void ApplySlow(double factor, double duration)
    {
        // Avec 50 % de résistance, un ralentissement à 0,5 devient 0,75
        _slowFactor = 1 - (1 - factor) * (1 - SlowResistance);
        _slowTimer = Math.Max(_slowTimer, duration);
    }
}
