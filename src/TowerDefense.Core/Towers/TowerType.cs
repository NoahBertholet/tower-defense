using TowerDefense.Core.Maps;

namespace TowerDefense.Core.Towers;

// Modèle de tour : les caractéristiques communes à toutes les tours d'un même type.
// Factory (pattern Factory) : sait fabriquer la bonne classe de tour pour ce type.
// Pour ajouter une tour : une sous-classe de Tower + une ligne ici. Game ne change pas (principe ouvert/fermé).
// Color : nom de couleur (simple texte, Core ne dépend pas d'Avalonia).
public record TowerType(string Name, int Damage, double Range, double Cooldown, int Cost,
                        Func<GridPosition, TowerType, Tower>? Factory = null,
                        string Color = "Gray")
{
    public static readonly TowerType Archer = new("Archer", Damage: 10, Range: 2.0, Cooldown: 0.5, Cost: 50,
        Color: "DarkGreen");

    public static readonly TowerType Mortier = new("Mortier", Damage: 30, Range: 3.5, Cooldown: 2.5, Cost: 100,
        Factory: (position, type) => new MortarTower(position, type), Color: "OrangeRed");

    public static readonly TowerType Frost = new("Frost", Damage: 0, Range: 2.5, Cooldown: 0.8, Cost: 60,
        Factory: (position, type) => new FrostTower(position, type), Color: "DeepSkyBlue");

    public static readonly IReadOnlyList<TowerType> All = new[] { Archer, Frost, Mortier };

    // Crée la tour de ce type sur la case donnée.
    // Sans Factory, c'est une tour normale (qui fait simplement des dégâts).
    public Tower Build(GridPosition position)
    {
        if (Factory is null)
            return new Tower(position, this);

        return Factory(position, this);
    }
}
