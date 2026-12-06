using TowerDefense.Core.Enemies;

namespace TowerDefense.Core.Waves;

// Une vague : combien d'ennemis de chaque type, et le % de PV qu'ils reçoivent.
// Les valeurs viennent des simulations d'équilibrage (difficulté progressive sur 10 vagues).
public record Wave(int Warriors, int Archers, int Tanks, int Drakes, int HealthPercent)
{
    // Ordre d'apparition mélangé : un de chaque type restant à chaque tour (W, A, T, D, W, A...)
    public IEnumerable<EnemyType> SpawnOrder()
    {
        int w = Warriors, a = Archers, t = Tanks, d = Drakes;
        while (w + a + t + d > 0)
        {
            if (w > 0) { w--; yield return EnemyType.Warrior; }
            if (a > 0) { a--; yield return EnemyType.Archer; }
            if (t > 0) { t--; yield return EnemyType.Tank; }
            if (d > 0) { d--; yield return EnemyType.Drake; }
        }
    }

    public int EnemyCount => Warriors + Archers + Tanks + Drakes;

    //                                         W   A   T  D   PV %
    public static readonly IReadOnlyList<Wave> All = new Wave[]
    {
        new(Warriors: 6,  Archers: 0,  Tanks: 0, Drakes: 0, HealthPercent: 60),    // 1 : très facile
        new(Warriors: 8,  Archers: 2,  Tanks: 0, Drakes: 0, HealthPercent: 80),    // 2
        new(Warriors: 8,  Archers: 6,  Tanks: 0, Drakes: 0, HealthPercent: 170),   // 3
        new(Warriors: 10, Archers: 4,  Tanks: 1, Drakes: 0, HealthPercent: 180),   // 4 : premier Tank
        new(Warriors: 8,  Archers: 8,  Tanks: 2, Drakes: 0, HealthPercent: 280),   // 5
        new(Warriors: 10, Archers: 6,  Tanks: 3, Drakes: 0, HealthPercent: 430),   // 6
        new(Warriors: 12, Archers: 10, Tanks: 4, Drakes: 0, HealthPercent: 430),   // 7
        new(Warriors: 12, Archers: 10, Tanks: 6, Drakes: 0, HealthPercent: 630),   // 8
        new(Warriors: 14, Archers: 12, Tanks: 8, Drakes: 0, HealthPercent: 680),   // 9
        new(Warriors: 10, Archers: 10, Tanks: 6, Drakes: 1, HealthPercent: 860),   // 10 : le Drake (boss)
    };
}
