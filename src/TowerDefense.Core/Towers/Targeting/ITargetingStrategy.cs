using TowerDefense.Core.Enemies;

namespace TowerDefense.Core.Towers.Targeting;

// Choisit une cible parmi les ennemis vivants et à portée de la tour
public interface ITargetingStrategy
{
    string Name { get; }
    Enemy? ChooseTarget(Tower tower, IEnumerable<Enemy> candidates);
}