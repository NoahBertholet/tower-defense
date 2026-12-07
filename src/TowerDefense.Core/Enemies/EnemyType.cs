namespace TowerDefense.Core.Enemies;

// Modèle d'ennemi : les caractéristiques communes à tous les ennemis d'un même type.
// IsFlying : passe au-dessus du feu au sol et de la file d'attente.
// SlowResistance : part du ralentissement ignorée (0 = aucune, 0.5 = moitié moins ralenti).
// Color / DisplaySize : apparence (nom de couleur, taille en fraction de case).
//   Simple texte : Core ne dépend pas d'Avalonia. Le ViewModel le transforme en pinceau.
// Ajouter un ennemi = une ligne ici, sans toucher au reste du code (principe ouvert/fermé).
public record EnemyType(string Name, double Speed, int Health, int Damage, double AttackCooldown, int Reward,
                        bool IsFlying = false, double SlowResistance = 0.0,
                        string Color = "Crimson", double DisplaySize = 0.6)
{
    public static readonly EnemyType Warrior = new("Warrior", Speed: 1.0, Health: 60, Damage: 1, AttackCooldown: 1.0, Reward: 7,
        Color: "Crimson", DisplaySize: 0.6);
    public static readonly EnemyType Archer = new("Archer", Speed: 1.4, Health: 40, Damage: 1, AttackCooldown: 0.7, Reward: 8,
        Color: "LimeGreen", DisplaySize: 0.45);
    public static readonly EnemyType Tank = new("Tank", Speed: 0.6, Health: 250, Damage: 3, AttackCooldown: 2.0, Reward: 21,
        SlowResistance: 0.5, Color: "DimGray", DisplaySize: 0.75);
    public static readonly EnemyType Drake = new("Drake", Speed: 0.9, Health: 300, Damage: 5, AttackCooldown: 1.5, Reward: 70,
        IsFlying: true, Color: "Purple", DisplaySize: 0.85);

    public static readonly IReadOnlyList<EnemyType> All = new[] { Archer, Warrior, Tank, Drake };
}
