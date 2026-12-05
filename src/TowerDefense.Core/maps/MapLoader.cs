using System.Xml;

namespace TowerDefense.Core.Maps;

public static class MapLoader
{
    public static Map FromFile(string filePath) =>
        FromLines(File.ReadAllLines(filePath));

    public static Map FromLines(IEnumerable<string> lines)
    {
        var rows = lines.Where(l => !string.IsNullOrWhiteSpace(l)).ToList();
        if (rows.Count == 0)
            throw new FormatException("La carte est vide.");

        int columns = rows[0].Length;
        var cells = new CellType[rows.Count, columns];
        GridPosition? spawn = null;
        GridPosition? basePosition = null;

        for (int r = 0; r < rows.Count; r++)
        {
            if (rows[r].Length != columns)
                throw new FormatException($"La ligne {r + 1} n'a pas {columns} colonnes.");

            for (int c = 0; c < columns; c++)
            {
                CellType type = ParseCell(rows[r][c]);
                cells[r, c] = type;
                if (type == CellType.Spawn) spawn = new GridPosition(r, c);
                if (type == CellType.Base) basePosition = new GridPosition(r, c);
            }
        }

        if (spawn is null) throw new FormatException("Aucun spawn (S) dans la carte.");
        if (basePosition is null) throw new FormatException("Aucune base (B) dans la carte.");

        var path = BuildPath(cells, spawn.Value, basePosition.Value);
        return new Map(cells, spawn.Value, basePosition.Value, path);
    }
    private static readonly Dictionary<char, CellType> Symbols = new()
    {
        ['S'] = CellType.Spawn,
        ['B'] = CellType.Base,
        ['#'] = CellType.Path,
        ['.'] = CellType.Buildable,
        ['X'] = CellType.Empty
    };

    private static CellType ParseCell(char symbol)
    {
        if (Symbols.TryGetValue(symbol, out CellType type))
            return type;

        throw new FormatException($"Symbole inconnu dans la carte : '{symbol}'");
    }


    private static List<GridPosition> BuildPath(CellType[,] cells, GridPosition spawn, GridPosition basePosition)
    {
        var path = new List<GridPosition> { spawn };
        var visited = new HashSet<GridPosition> { spawn };
        GridPosition current = spawn;

        while (current != basePosition)
        {
            GridPosition? next = null;
            foreach (GridPosition n in current.Neighbors())
            {
                if (!IsInside(cells, n) || visited.Contains(n)) continue;
                CellType t = cells[n.Row, n.Column];
                if (t == CellType.Path || t == CellType.Base)
                {
                    next = n;
                    break;
                }
            }

            if (next is null)
                throw new FormatException($"Chemin interrompu en ({current.Row}, {current.Column}).");

            current = next.Value;
            visited.Add(current);
            path.Add(current);
        }

        return path;
    }

    private static bool IsInside(CellType[,] cells, GridPosition p) =>
        p.Row >= 0 && p.Row < cells.GetLength(0) && p.Column >= 0 && p.Column < cells.GetLength(1);
}