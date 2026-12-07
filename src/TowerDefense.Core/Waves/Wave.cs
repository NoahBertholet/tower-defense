using TowerDefense.Core.Enemies;

namespace TowerDefense.Core.Waves;

// Un groupe d'ennemis identiques dans une vague
public record WaveGroup(EnemyType Type, int Count);

// Une vague : des groupes d'ennemis + le % de PV qu'ils reçoivent.
// Ajouter un type d'ennemi ne demande pas de modifier cette classe (principe ouvert/fermé).
public record Wave(IReadOnlyList<WaveGroup> Groups, int HealthPercent)
{
    public int EnemyCount => Groups.Sum(g => g.Count);

    // Les ennemis au sol d'abord, les volants ensuite (sinon ils doubleraient toute la file),
    // et dans chaque catégorie les plus résistants d'abord : ils ouvrent la marche
    public IEnumerable<EnemyType> SpawnOrder()
    {
        foreach (WaveGroup group in Groups.OrderBy(g => g.Type.IsFlying)          // au sol (false) avant volants (true)
                                              .ThenByDescending(g => g.Type.Health))
            for (int i = 0; i < group.Count; i++)
                yield return group.Type;
    }
}