using TowerDefense.Core.Maps;

namespace TowerDefense.Core.Enemies;

public class Enemy
{
    private readonly IReadOnlyList<GridPosition> _path;
    private double _distance;   // nombre de cases parcourues depuis le spawn

    public Enemy(IReadOnlyList<GridPosition> path, double speed)
    {
        _path = path;
        Speed = speed;
    }

    public double Speed { get; }   // en cases par seconde

    public bool HasReachedBase => _distance >= _path.Count - 1;

    public void Update(double deltaSeconds)
    {
        if (HasReachedBase) return;
        _distance = Math.Min(_distance + Speed * deltaSeconds, _path.Count - 1);
    }

    public Position Position
    {
        get
        {
            int index = (int)_distance;
            if (index >= _path.Count - 1)
                return new Position(_path[^1].Column, _path[^1].Row);

            double t = _distance - index;          // entre 0 et 1
            GridPosition from = _path[index];
            GridPosition to = _path[index + 1];

            return new Position(
                from.Column + (to.Column - from.Column) * t,
                from.Row + (to.Row - from.Row) * t);
        }
    }
}