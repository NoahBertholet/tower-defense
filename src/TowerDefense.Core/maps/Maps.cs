namespace TowerDefense.Core.Maps;

public class Map
{
    private readonly CellType[,] _cells;

    public Map(CellType[,] cells, GridPosition spawn, GridPosition basePosition,
               IReadOnlyList<GridPosition> path)
    {
        _cells = (CellType[,])cells.Clone();   // copie défensive
        Spawn = spawn;
        Base = basePosition;
        Path = path;
    }

    public int Rows => _cells.GetLength(0);
    public int Columns => _cells.GetLength(1);
    public GridPosition Spawn { get; }
    public GridPosition Base { get; }
    public IReadOnlyList<GridPosition> Path { get; }   // ordonné : Spawn -> Base

    public bool IsInside(GridPosition p) =>
        p.Row >= 0 && p.Row < Rows && p.Column >= 0 && p.Column < Columns;

    public CellType GetCell(GridPosition p) => _cells[p.Row, p.Column];

    public bool IsBuildable(GridPosition p) =>
        IsInside(p) && GetCell(p) == CellType.Buildable;
}
