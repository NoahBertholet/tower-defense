namespace TowerDefense.Core.Towers;

// Modèle de tour : les caractéristiques communes à toutes les tours d'un même type.
// Un record compare par valeur : deux TowerType identiques sont égaux (pratique comme clé de dictionnaire).
public record TowerType(string Name, int Damage, double Range, double Cooldown)
{
    public static readonly TowerType Archer = new("Archer", Damage: 1, Range: 2.0, Cooldown: 0.5);
    public static readonly TowerType Canon = new("Canon", Damage: 3, Range: 1.5, Cooldown: 1.5);
    public static readonly TowerType Sniper = new("Sniper", Damage: 5, Range: 4.0, Cooldown: 3.0);
}
