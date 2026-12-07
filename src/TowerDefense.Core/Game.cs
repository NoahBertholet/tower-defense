using TowerDefense.Core.Enemies;
using TowerDefense.Core.Maps;
using TowerDefense.Core.Towers;
using TowerDefense.Core.Waves;
using TowerDefense.Core.Scores;

namespace TowerDefense.Core;

public class Game
{
    private readonly List<Enemy> _enemies = new();
    private readonly List<Tower> _towers = new();

    // Vagues
    public const double SpawnInterval = 1.0;        // un ennemi par seconde
    public const double PauseBetweenWaves = 15.0;   // secondes entre la fin d'une vague et la suivante
    public const int WaveBonus = 20;                // or gagné à la fin de chaque vague

    public const double MinGap = 0.5;               // écart minimum entre deux ennemis, en cases
    private readonly IReadOnlyList<Wave> _waves;
    private readonly Queue<EnemyType> _toSpawn = new();   // ennemis de la vague pas encore apparus
    private double _spawnTimer;
    private int _healthPercent;
    private bool _waveCleared;

    public Game(Map map, int baseHealth, int startingGold = 0, IReadOnlyList<Wave>? waves = null)
    {
        Map = map;
        BaseHealth = baseHealth;
        Gold = startingGold;
        _waves = waves ?? Array.Empty<Wave>();
    }

    public Map Map { get; }
    public int BaseHealth { get; private set; }

    public int Gold { get; private set; }

    // Statistiques de la partie (pour les meilleurs scores)
    public int WavesWon { get; private set; }
    public int Kills { get; private set; }
    public double TimeAlive { get; private set; }   // secondes de jeu depuis « Lancer le jeu »
    public int GoldSpent { get; private set; }      // achats + améliorations − reventes

    public bool IsOver => State is GameState.Won or GameState.Lost;

    public IReadOnlyList<Enemy> Enemies => _enemies;
    public IReadOnlyList<Tower> Towers => _towers;

    // Toutes les zones de feu en cours (pour l'affichage)
    public IEnumerable<BurningZone> BurningZones => _towers.OfType<MortarTower>().SelectMany(m => m.Zones);

    // La case où les ennemis s'arrêtent pour frapper la base (avant-dernière case du chemin)
    public GridPosition StopCell => Map.Path[Math.Max(0, Map.Path.Count - 2)];
    public int EnemiesAtBase => _enemies.Count(e => e.IsAtBase);
    public Tower? BaseCannon { get; private set; }

    public GameState State { get; private set; } = GameState.NotStarted;
    public int WaveNumber { get; private set; }            // 0 tant que le jeu n'est pas lancé
    public int WaveCount => _waves.Count;
    public double TimeBeforeNextWave { get; private set; }
    public bool IsBetweenWaves => State == GameState.Playing && _waveCleared;

    // Multiplicateurs du godmode, appliqués à toutes les tours (1 = normal)
    public double DamageMultiplier { get; private set; } = 1.0;
    public double FireRateMultiplier { get; private set; } = 1.0;

    public Enemy SpawnEnemy(double speed, int health, int damage, double attackCooldown)
    {
        var enemy = new Enemy(Map.Path, speed, health, damage, attackCooldown);
        _enemies.Add(enemy);
        return enemy;
    }

    public Enemy SpawnEnemy(EnemyType type, int healthPercent = 100)
    {
        var enemy = new Enemy(Map.Path, type, healthPercent);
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

    // Bâtit une tour : la case doit être libre et constructible
    public Tower? BuildTower(GridPosition position, TowerType type)
    {
        if (IsOver) return null;   // partie finie : plus rien ne bouge
        if (Gold < type.Cost || !CanPlaceTower(position)) return null;

        Tower tower = type.Build(position);
        AddTower(tower);
        Gold -= type.Cost;
        GoldSpent += type.Cost;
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

    // Bouton « Lancer le jeu »
    public void Start()
    {
        if (State != GameState.NotStarted || _waves.Count == 0) return;

        State = GameState.Playing;
        StartWave(1);
    }

    public void Update(double deltaSeconds)
    {
        if (State is GameState.Won or GameState.Lost) return;   // partie terminée : tout est figé

        if (State == GameState.Playing)
        {
            TimeAlive += deltaSeconds;
            UpdateWaves(deltaSeconds);
        }

        // Du plus avancé au moins avancé : chacun reste derrière celui qui le précède
        Enemy? ahead = null;
        foreach (Enemy enemy in _enemies.OrderByDescending(e => e.Progress).ToList())
        {
            if (!enemy.IsAtBase)
            {
                // Pas de file sur la dernière case : tous peuvent y rejoindre la base et frapper.
                // Un volant passe au-dessus de la file : il n'est jamais limité.
                double limit = enemy.IsFlying || ahead is null || ahead.IsAtBase
                    ? double.MaxValue
                    : ahead.Progress - MinGap;
                enemy.Update(deltaSeconds, limit);                     // il avance
            }
            else if (enemy.TryAttack(deltaSeconds))
                BaseHealth = Math.Max(0, BaseHealth - enemy.Damage);   // il frappe la base

            if (!enemy.IsFlying)
                ahead = enemy;   // un volant ne bloque personne
        }

        foreach (Tower tower in _towers)
            tower.Update(deltaSeconds, _enemies);                      // les tours tirent

        var dead = _enemies.Where(e => e.IsDead).ToList();
        Kills += dead.Count;
        Gold += dead.Sum(e => e.Reward);
        // Seuls les ennemis morts disparaissent
        _enemies.RemoveAll(e => e.IsDead);

        if (BaseHealth <= 0)
            State = GameState.Lost;
    }

    private void StartWave(int number)
    {
        WaveNumber = number;
        Wave wave = _waves[number - 1];

        _toSpawn.Clear();
        foreach (EnemyType type in wave.SpawnOrder())
            _toSpawn.Enqueue(type);

        _healthPercent = wave.HealthPercent;
        _spawnTimer = 0;          // le premier ennemi apparaît tout de suite
        _waveCleared = false;
        TimeBeforeNextWave = 0;
    }

    private void UpdateWaves(double deltaSeconds)
    {
        // 1. Faire apparaître les ennemis de la vague, un par SpawnInterval
        if (_toSpawn.Count > 0)
        {
            _spawnTimer -= deltaSeconds;
            if (_spawnTimer <= 0)
            {
                SpawnEnemy(_toSpawn.Dequeue(), _healthPercent);
                _spawnTimer = SpawnInterval;
            }
            return;
        }

        // 2. Tous sont apparus : on attend qu'ils soient tous morts
        if (_enemies.Count > 0) return;

        // 3. Vague terminée : bonus, puis victoire ou pause avant la suivante
        if (!_waveCleared)
        {
            _waveCleared = true;
            Gold += WaveBonus;
            WavesWon++;

            if (WaveNumber >= _waves.Count)
                State = GameState.Won;
            else
                TimeBeforeNextWave = PauseBetweenWaves;
            return;
        }

        TimeBeforeNextWave = Math.Max(0, TimeBeforeNextWave - deltaSeconds);
        if (TimeBeforeNextWave == 0)
            StartWave(WaveNumber + 1);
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

    public bool UpgradeTower(Tower tower)
    {
        if (IsOver) return false;
        if (!tower.CanUpgrade || Gold < tower.UpgradeCost)
            return false;

        Gold -= tower.UpgradeCost;
        GoldSpent += tower.UpgradeCost;   // AVANT Upgrade() : après, le prix est celui du niveau suivant
        tower.Upgrade();
        return true;
    }

    public bool SellTower(Tower tower)
    {
        if (IsOver) return false;   // pas de revente après la fin (sinon on triche sur l'or dépensé)
        if (tower.Type is null || !_towers.Remove(tower))
            return false;

        Gold += tower.SellValue;
        GoldSpent -= tower.SellValue;
        return true;
    }

    // La ligne de tableau correspondant à cette partie
    public HighScore CreateHighScore(string playerName) =>
        new(playerName, WavesWon, Kills, (int)TimeAlive, GoldSpent, State == GameState.Won, DateTime.Now);
}
