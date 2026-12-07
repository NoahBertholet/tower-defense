using TowerDefense.Core.Enemies;

namespace TowerDefense.Core.Waves;

// Lit les vagues dans un fichier texte. Une ligne = une vague :
//   PV%  Nom:nombre Nom:nombre ...
// Les lignes vides et celles qui commencent par # sont ignorées.
public static class WaveLoader
{
    public static IReadOnlyList<Wave> FromFile(string filePath) =>
        FromLines(File.ReadAllLines(filePath));

    public static IReadOnlyList<Wave> FromLines(IEnumerable<string> lines, IEnumerable<EnemyType>? knownTypes = null)
    {
        // On retrouve un type d'ennemi par son nom (majuscules/minuscules ignorées)
        var types = (knownTypes ?? EnemyType.All).ToDictionary(t => t.Name, StringComparer.OrdinalIgnoreCase);
        var waves = new List<Wave>();
        int lineNumber = 0;

        foreach (string raw in lines)
        {
            lineNumber++;
            string line = raw.Trim();
            if (line.Length == 0 || line.StartsWith('#')) continue;

            string[] parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (!int.TryParse(parts[0], out int healthPercent) || healthPercent <= 0)
                throw new FormatException($"Ligne {lineNumber} : pourcentage de PV invalide « {parts[0]} ».");

            var groups = new List<WaveGroup>();
            foreach (string part in parts.Skip(1))
            {
                string[] pair = part.Split(':');
                if (pair.Length != 2 || !types.TryGetValue(pair[0], out EnemyType? type))
                    throw new FormatException($"Ligne {lineNumber} : ennemi inconnu « {part} ».");
                if (!int.TryParse(pair[1], out int count) || count <= 0)
                    throw new FormatException($"Ligne {lineNumber} : nombre invalide « {part} ».");
                groups.Add(new WaveGroup(type, count));
            }

            if (groups.Count == 0)
                throw new FormatException($"Ligne {lineNumber} : la vague ne contient aucun ennemi.");
            waves.Add(new Wave(groups, healthPercent));
        }

        if (waves.Count == 0)
            throw new FormatException("Le fichier ne contient aucune vague.");
        return waves;
    }
}