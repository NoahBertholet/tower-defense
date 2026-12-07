using TowerDefense.Core.Enemies;

namespace TowerDefense.Core.Towers;

// Zone de feu laissée au sol par le mortier
public class BurningZone
{
    public const double Radius = 1.0;           // en cases
    public const double Duration = 3.0;         // secondes
    public const int DamagePerSecond = 15;

    private double _damageBuffer;   // dégâts pas encore appliqués (fraction < 1)

    public BurningZone(Position center)
    {
        Center = center;
        TimeLeft = Duration;
    }

    public Position Center { get; }
    public double TimeLeft { get; private set; }
    public bool IsOver => TimeLeft <= 0;

    public bool Contains(Enemy enemy)
    {
        double dx = enemy.Position.X - Center.X;
        double dy = enemy.Position.Y - Center.Y;
        return dx * dx + dy * dy <= Radius * Radius;
    }

    public void Update(double deltaSeconds, IEnumerable<Enemy> enemies)
    {
        double time = Math.Min(deltaSeconds, TimeLeft);
        TimeLeft -= time;

        _damageBuffer += DamagePerSecond * time;
        int damage = (int)_damageBuffer;     // on n'applique que la partie entière
        if (damage == 0) return;
        _damageBuffer -= damage;

        foreach (Enemy enemy in enemies)
            if (!enemy.IsDead && !enemy.IsFlying && Contains(enemy))   // les volants passent au-dessus
                enemy.TakeDamage(damage);
    }
}
