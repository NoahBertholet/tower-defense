using TowerDefense.Core.Enemies;

namespace TowerDefense.Core.Enemies;

// Modèle de tour : les caractéristiques communes à toutes les tours d'un même type.
// Un record compare par valeur : deux TowerType identiques sont égaux (pratique comme clé de dictionnaire).
public record EnemyType(string Name, double Speed, int Health, int Damage, double AttackCooldown, int Reward)
{
    public static readonly EnemyType Warrior = new("Warrior", Speed: 1.0, Health: 60, Damage: 1, AttackCooldown: 1.0, Reward: 7);
    public static readonly EnemyType Archer = new("Archer", Speed: 1.4, Health: 40, Damage: 1, AttackCooldown: 0.7, Reward: 8);
    public static readonly EnemyType Tank = new("Tank", Speed: 0.6, Health: 250, Damage: 3, AttackCooldown: 2.0, Reward: 21);
    public static readonly EnemyType Drake = new("Drake", Speed: 0.9, Health: 500, Damage: 5, AttackCooldown: 1.5, Reward: 70);
    public static readonly IReadOnlyList<EnemyType> All = new[] { Archer, Warrior, Tank, Drake };
}