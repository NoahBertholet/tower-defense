namespace TowerDefense.Core.Towers.Targeting;

// Une seule instance de chaque stratégie, partagée par toutes les tours
public static class TargetingStrategies
{
    public static readonly ITargetingStrategy First = new FirstStrategy();
    public static readonly ITargetingStrategy Nearest = new NearestStrategy();
    public static readonly ITargetingStrategy Weakest = new WeakestStrategy();

    public static readonly IReadOnlyList<ITargetingStrategy> All = new[] { First, Nearest, Weakest };
}