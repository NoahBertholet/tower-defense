using TowerDefense.Core.Towers;

namespace TowerDefense.Core.Powers;

// Zone posée par le joueur : les tours dedans font plus de dégâts et tirent plus vite
public class GodModeZone
{
    public const double Radius = 2.5;               // en cases
    public const double Duration = 8.0;             // secondes
    public const double DamageMultiplier = 2.0;
    public const double FireRateMultiplier = 2.0;

    public GodModeZone(Position center)
    {
        Center = center;
        TimeLeft = Duration;
    }

    public Position Center { get; }
    public double TimeLeft { get; private set; }
    public bool IsOver => TimeLeft <= 0;

    public bool Contains(Tower tower)
    {
        double dx = tower.Position.Column - Center.X;
        double dy = tower.Position.Row - Center.Y;
        return dx * dx + dy * dy <= Radius * Radius;
    }

    public void Update(double deltaSeconds)
    {
        TimeLeft -= Math.Min(deltaSeconds, TimeLeft);
    }
}
