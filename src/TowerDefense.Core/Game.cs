using TowerDefense.Core.Enemies;
using TowerDefense.Core.Maps;
using TowerDefense.Core.Towers;

namespace TowerDefense.Core;

public class Game
{
    private readonly List<Enemy> _enemies = new();
    private readonly List<Tower> _towers = new();
    private readonly Dictionary<TowerType, int> _stock = new();   // tours encore à bâtir

    public Game(Map map, int baseHealth)
    {
        Map = map;
        BaseHealth = baseHealth;
    }

    public Map Map { get; }
    public int BaseHealth { get; private set; }
    public IReadOnlyList<Enemy> Enemies => _enemies;
    public IReadOnlyList<Tower> Towers => _towers;
    public Tower? BaseCannon { get; private set; }
    public IReadOnlyDictionary<TowerType, int> Stock => _stock;

    // Multiplicateurs du godmode, appliqués à toutes les tours (1 = normal)
    public double DamageMultiplier { get; private set; } = 1.0;
    public double FireRateMultiplier { get; private set; } = 1.0;

    public Enemy SpawnEnemy(double speed, int health, int damage, double attackCooldown)
    {
        var enemy = new Enemy(Map.Path, speed, health, damage, attackCooldown);
        _enemies.Add(enemy);
        return enemy;
    }

    // Une tour se pose uniquement sur une case constructible et libre
    public bool CanPlaceTower(GridPosition position) =>
        Map.IsBuildable(position) && !_towers.Any(t => t.Position == position);

    public Tower? PlaceTower(GridPosition position, int damage, double range, double cooldown)
    {
        if (!CanPlaceTower(position)) return null;

        var tower = new Tower(position, damage, range, cooldown);
        AddTower(tower);
        return tower;
    }

    public void AddToStock(TowerType type, int count)
    {
        if (count <= 0) throw new ArgumentOutOfRangeException(nameof(count));
        _stock[type] = StockOf(type) + count;
    }

    public int StockOf(TowerType type) => _stock.TryGetValue(type, out int n) ? n : 0;

    // Bâtit une tour du stock : il faut qu'il en reste et que la case soit libre et constructible
    public Tower? BuildTower(GridPosition position, TowerType type)
    {
        if (StockOf(type) == 0 || !CanPlaceTower(position)) return null;

        var tower = new Tower(position, type);
        AddTower(tower);
        _stock[type]--;
        return tower;
    }

    // Le canon de la base est une tour comme les autres, placée sur la case de la base
    public Tower InstallBaseCannon(int damage, double range, double cooldown)
    {
        if (BaseCannon is not null)
            throw new InvalidOperationException("La base a déjà un canon.");

        BaseCannon = new Tower(Map.Base, damage, range, cooldown);
        AddTower(BaseCannon);
        return BaseCannon;
    }

    public void SetGodMode(double damageMultiplier, double fireRateMultiplier)
    {
        DamageMultiplier = damageMultiplier;
        FireRateMultiplier = fireRateMultiplier;
        foreach (Tower tower in _towers)
            ApplyMultipliers(tower);
    }

    public void Update(double deltaSeconds)
    {
        foreach (Enemy enemy in _enemies)
        {
            if (!enemy.IsAtBase)
                enemy.Update(deltaSeconds);                            // il avance
            else if (enemy.TryAttack(deltaSeconds))
                BaseHealth = Math.Max(0, BaseHealth - enemy.Damage);   // il frappe la base
        }

        foreach (Tower tower in _towers)
            tower.Update(deltaSeconds, _enemies);                      // les tours tirent

        // Seuls les ennemis morts disparaissent
        _enemies.RemoveAll(e => e.IsDead);
    }

    private void AddTower(Tower tower)
    {
        ApplyMultipliers(tower);   // une nouvelle tour profite aussi du godmode en cours
        _towers.Add(tower);
    }

    private void ApplyMultipliers(Tower tower)
    {
        tower.DamageMultiplier = DamageMultiplier;
        tower.FireRateMultiplier = FireRateMultiplier;
    }
}
