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

    public Enemy SpawnEnemy(double speed, int health, int damage, double attackCooldown)
    {
        var enemy = new Enemy(Map.Path, speed, health, damage, attackCooldown);
        _enemies.Add(enemy);
        return enemy;
    }

    public void Update(double deltaSeconds)
    {
        foreach (Enemy enemy in _enemies)
        {
            if (!enemy.IsAtBase)
                enemy.Update(deltaSeconds);                 // il avance
            else if (enemy.TryAttack(deltaSeconds))
                BaseHealth = Math.Max(0, BaseHealth - enemy.Damage);   // il frappe la base
        }

        // Seuls les ennemis morts disparaissent
        _enemies.RemoveAll(e => e.IsDead);
    }
}
