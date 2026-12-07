using TowerDefense.Core.Enemies;
using TowerDefense.Core.Maps;
using TowerDefense.Core.Powers;
using TowerDefense.Core.Scores;
using TowerDefense.Core.Towers;
using TowerDefense.Core.Waves;

namespace TowerDefense.Core;

public class Game
{
    // ───────────── Constantes ─────────────

    public const double SpawnInterval = 1.0;        // un ennemi par seconde
    public const double PauseBetweenWaves = 15.0;   // secondes entre la fin d'une vague et la suivante
    public const int WaveBonus = 20;                // or gagné à la fin de chaque vague
    public const double MinGap = 0.5;               // écart minimum entre deux ennemis, en cases
    public const double GodModeCooldown = 45.0;     // secondes avant de pouvoir relancer le godmode

    // ───────────── Champs ─────────────

    private readonly List<Enemy> _enemies = new();
    private readonly List<Tower> _towers = new();

    private readonly IReadOnlyList<Wave> _waves;
    private readonly Queue<EnemyType> _toSpawn = new();   // ennemis de la vague pas encore apparus
    private double _spawnTimer;
    private int _healthPercent;
    private bool _waveCleared;

    // ───────────── Constructeur ─────────────

    public Game(Map map, int baseHealth, int startingGold = 0, IReadOnlyList<Wave>? waves = null)
    {
        Map = map;
        BaseHealth = baseHealth;
        Gold = startingGold;
        _waves = waves ?? Array.Empty<Wave>();
    }

    // ───────────── Propriétés : carte et base ─────────────

    public Map Map { get; }
    public int BaseHealth { get; private set; }
    public Tower? BaseCannon { get; private set; }

    // La case où les ennemis s'arrêtent pour frapper la base (avant-dernière case du chemin)
    public GridPosition StopCell => Map.Path[Math.Max(0, Map.Path.Count - 2)];
    public int EnemiesAtBase => _enemies.Count(e => e.IsAtBase);

    // ───────────── Propriétés : ennemis, tours, zones ─────────────

    public IReadOnlyList<Enemy> Enemies => _enemies;
    public IReadOnlyList<Tower> Towers => _towers;

    // Toutes les zones de feu en cours (pour l'affichage)
    public IEnumerable<BurningZone> BurningZones => _towers.OfType<MortarTower>().SelectMany(m => m.Zones);

    // ───────────── Propriétés : état de la partie et vagues ─────────────

    public GameState State { get; private set; } = GameState.NotStarted;
    public bool IsOver => State is GameState.Won or GameState.Lost;

    public int WaveNumber { get; private set; }            // 0 tant que le jeu n'est pas lancé
    public int WaveCount => _waves.Count;
    public double TimeBeforeNextWave { get; private set; }
    public bool IsBetweenWaves => State == GameState.Playing && _waveCleared;

    // ───────────── Propriétés : économie et statistiques ─────────────

    public int Gold { get; private set; }

    public int WavesWon { get; private set; }
    public int Kills { get; private set; }
    public double TimeAlive { get; private set; }   // secondes de jeu depuis « Lancer le jeu »
    public int GoldSpent { get; private set; }      // achats + améliorations − reventes

    // ───────────── Propriétés : godmode ─────────────

    public GodModeZone? GodMode { get; private set; }          // null = pas de godmode actif
    public double GodModeCooldownLeft { get; private set; }
    public bool CanUseGodMode => State == GameState.Playing && GodModeCooldownLeft <= 0;

    // ───────────── Déroulement de la partie ─────────────

    // Bouton « Lancer le jeu »
    public void Start()
    {
        if (State != GameState.NotStarted || _waves.Count == 0) return;

        State = GameState.Playing;
        StartWave(1);
    }

    public void Update(double deltaSeconds)
    {
        if (IsOver) return;   // partie terminée : tout est figé

        if (State == GameState.Playing)
        {
            TimeAlive += deltaSeconds;
            UpdateWaves(deltaSeconds);
            UpdateGodMode(deltaSeconds);
        }

        MoveEnemies(deltaSeconds);

        ApplyGodMode();                                // AVANT le tir : les tours dans la zone sont boostées
        foreach (Tower tower in _towers)
            tower.Update(deltaSeconds, _enemies);      // les tours tirent

        RemoveDeadEnemies();

        if (BaseHealth <= 0)
            State = GameState.Lost;
    }

    // ───────────── Ennemis ─────────────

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

    // ───────────── Tours ─────────────

    // Une tour se pose uniquement sur une case constructible et libre
    public bool CanPlaceTower(GridPosition position) =>
        Map.IsBuildable(position) && !_towers.Any(t => t.Position == position);

    public Tower? PlaceTower(GridPosition position, int damage, double range, double cooldown)
    {
        if (!CanPlaceTower(position)) return null;

        var tower = new Tower(position, damage, range, cooldown);
        _towers.Add(tower);
        return tower;
    }

    // Bâtit une tour achetée au magasin : il faut assez d'or et une case libre
    public Tower? BuildTower(GridPosition position, TowerType type)
    {
        if (IsOver) return null;   // partie finie : plus rien ne bouge
        if (Gold < type.Cost || !CanPlaceTower(position)) return null;

        Tower tower = type.Build(position);
        _towers.Add(tower);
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
        _towers.Add(BaseCannon);
        return BaseCannon;
    }

    public bool UpgradeTower(Tower tower)
    {
        if (IsOver) return false;
        if (!tower.CanUpgrade || Gold < tower.UpgradeCost) return false;

        Gold -= tower.UpgradeCost;
        GoldSpent += tower.UpgradeCost;   // AVANT Upgrade() : après, le prix est celui du niveau suivant
        tower.Upgrade();
        return true;
    }

    public bool SellTower(Tower tower)
    {
        if (IsOver) return false;   // pas de revente après la fin (sinon on triche sur l'or dépensé)
        if (tower.Type is null || !_towers.Remove(tower)) return false;

        Gold += tower.SellValue;
        GoldSpent -= tower.SellValue;
        return true;
    }

    // ───────────── Godmode ─────────────

    // Pose une zone de godmode centrée sur « center » (en cases).
    // Renvoie false si le godmode est encore en recharge ou si la partie n'est pas en cours.
    public bool ActivateGodMode(Position center)
    {
        if (!CanUseGodMode) return false;

        GodMode = new GodModeZone(center);
        GodModeCooldownLeft = GodModeCooldown;
        ApplyGodMode();   // effet immédiat, sans attendre le prochain Update
        return true;
    }

    // ───────────── Scores ─────────────

    // La ligne de tableau correspondant à cette partie
    public HighScore CreateHighScore(string playerName) =>
        new(playerName, WavesWon, Kills, (int)TimeAlive, GoldSpent, State == GameState.Won, DateTime.Now);

    // ───────────── Méthodes privées : vagues ─────────────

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

    // ───────────── Méthodes privées : ennemis ─────────────

    // Du plus avancé au moins avancé : chacun reste derrière celui qui le précède
    private void MoveEnemies(double deltaSeconds)
    {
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
    }

    // Seuls les ennemis morts disparaissent (ils rapportent de l'or)
    private void RemoveDeadEnemies()
    {
        var dead = _enemies.Where(e => e.IsDead).ToList();
        Kills += dead.Count;
        Gold += dead.Sum(e => e.Reward);
        _enemies.RemoveAll(e => e.IsDead);
    }

    // ───────────── Méthodes privées : godmode ─────────────

    private void UpdateGodMode(double deltaSeconds)
    {
        GodModeCooldownLeft = Math.Max(0, GodModeCooldownLeft - deltaSeconds);

        if (GodMode is null) return;
        GodMode.Update(deltaSeconds);
        if (GodMode.IsOver)
            GodMode = null;   // fin de l'effet : ApplyGodMode remettra les tours à la normale
    }

    // Les tours dans la zone sont boostées, toutes les autres reviennent à la normale
    private void ApplyGodMode()
    {
        foreach (Tower tower in _towers)
        {
            bool boosted = GodMode?.Contains(tower) == true;
            tower.DamageMultiplier = boosted ? GodModeZone.DamageMultiplier : 1.0;
            tower.FireRateMultiplier = boosted ? GodModeZone.FireRateMultiplier : 1.0;
        }
    }
}
