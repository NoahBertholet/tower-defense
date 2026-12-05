namespace TowerDefense.Core.Maps;

public readonly record struct GridPosition(int Row, int Column)
{
    // Les 4 cases voisines (haut, bas, gauche, droite)
    public IEnumerable<GridPosition> Neighbors()
    {
        yield return new GridPosition(Row - 1, Column);
        yield return new GridPosition(Row + 1, Column);
        yield return new GridPosition(Row, Column - 1);
        yield return new GridPosition(Row, Column + 1);
    }
}