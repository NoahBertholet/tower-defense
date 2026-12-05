using TowerDefense.Core.Enemies;
using TowerDefense.Core.Maps;

namespace TowerDefense.Core;

public class Game
{
    private readonly List<Enemy> _enemies = new();

    public Game(Map map, int baseHealth)
    {
        Map = map;
        BaseHealth = baseHealth;
    }

    public Map Map { get; }
    public int BaseHealth { get; private set; }
    public IReadOnlyList<Enemy> Enemies => _enemies;

    public Enemy SpawnEnemy(double speed)
    {
        var enemy = new Enemy(Map.Path, speed);
        _enemies.Add(enemy);
        return enemy;
    }

    public void Update(double deltaSeconds)
    {
        foreach (Enemy enemy in _enemies)
            enemy.Update(deltaSeconds);

        int arrived = _enemies.RemoveAll(e => e.HasReachedBase);
        BaseHealth -= arrived;   // plus tard : dégâts selon le type d'ennemi
    }
}
