namespace TowerDefense.Core.Towers;

// Modèle de tour : les caractéristiques communes à toutes les tours d'un même type.
// Un record compare par valeur : deux TowerType identiques sont égaux (pratique comme clé de dictionnaire).
public record TowerType(string Name, int Damage, double Range, double Cooldown, int Cost)
{
    public static readonly TowerType Archer = new("Archer", Damage: 10, Range: 2.0, Cooldown: 0.5, Cost: 50);
    public static readonly TowerType Mortier = new("Mortier", Damage: 30, Range: 3.5, Cooldown: 2.5, Cost: 100);
    public static readonly TowerType Frost = new("Frost", Damage: 0, Range: 2.5, Cooldown: 0.8, Cost: 60);
    public static readonly IReadOnlyList<TowerType> All = new[] { Archer, Frost, Mortier };
}

