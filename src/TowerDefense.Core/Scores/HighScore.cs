namespace TowerDefense.Core.Scores;

// Une partie terminée, telle qu'elle apparaît dans le tableau des meilleurs scores.
// IComparable : sait se comparer à une autre partie, donc List.Sort() classe tout le tableau.
public record HighScore(string Name, int WavesWon, int Kills, int SecondsAlive, int GoldSpent,
                        bool Won, DateTime Date) : IComparable<HighScore>
{
    // Résultat négatif = « this » est MEILLEUR, il sera placé avant « other »
    public int CompareTo(HighScore? other)
    {
        if (other is null) return -1;

        int result = other.WavesWon.CompareTo(WavesWon);      // 1. plus de vagues gagnées
        if (result != 0) return result;

        result = other.Kills.CompareTo(Kills);                 // 2. plus d'ennemis tués
        if (result != 0) return result;

        if (!(Won && other.Won))                               // 3. plus longtemps en vie
        {                                                      //    (sauf entre deux gagnants)
            result = other.SecondsAlive.CompareTo(SecondsAlive);
            if (result != 0) return result;
        }

        return GoldSpent.CompareTo(other.GoldSpent);           // 4. MOINS d'or dépensé
    }
}