using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TowerDefense.Core;
using TowerDefense.Core.Enemies;
using TowerDefense.Core.Maps;
using TowerDefense.Core.Scores;
using TowerDefense.Core.Towers;
using TowerDefense.Core.Towers.Targeting;
using TowerDefense.Core.Waves;
using TowerDefense.Core.Powers;

namespace TowerDefense.App.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    // ───────────── Champs ─────────────

    private readonly Map _map;
    private readonly string _wavesPath;
    private Game _game;   // pas readonly : « Recommencer » crée une nouvelle partie
    private readonly HighScoreTable _highScores = new(new JsonHighScoreRepository(JsonHighScoreRepository.DefaultPath));
    private readonly DispatcherTimer _timer;
    private readonly Stopwatch _stopwatch = new();
    private double _lastTime;

    // ───────────── Constructeur ─────────────

    public MainViewModel()
    {
        // La carte
        string mapPath = Path.Combine(AppContext.BaseDirectory, "Maps", "level1.txt");
        _map = MapLoader.FromFile(mapPath);

        Columns = _map.Columns;
        for (int r = 0; r < _map.Rows; r++)
            for (int c = 0; c < _map.Columns; c++)
            {
                var position = new GridPosition(r, c);
                Cells.Add(new CellViewModel(position, _map.GetCell(position)));
            }

        // Les tours du magasin
        foreach (TowerType type in TowerType.All)
            Stock.Add(new TowerStockViewModel(type));
        SelectedStock = Stock.FirstOrDefault();

        // La partie, avec ses vagues
        _wavesPath = Path.Combine(AppContext.BaseDirectory, "Maps", "waves.txt");
        _game = CreateGame();

        StopCellLeft = _game.StopCell.Column * EnemyViewModel.CellSize + 22;
        StopCellTop = _game.StopCell.Row * EnemyViewModel.CellSize + 22;

        ResetView();


        // La boucle de jeu : environ 60 images par seconde
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        _timer.Tick += OnTick;
        _stopwatch.Start();
        _timer.Start();
    }

    // ───────────── Carte et éléments affichés ─────────────

    public int Columns { get; }
    public ObservableCollection<CellViewModel> Cells { get; } = new();
    public ObservableCollection<EnemyViewModel> Enemies { get; } = new();
    public ObservableCollection<TowerViewModel> Towers { get; } = new();
    public ObservableCollection<BurningZoneViewModel> BurningZones { get; } = new();

    // Compteur affiché sur la case où les ennemis frappent la base
    public double StopCellLeft { get; }
    public double StopCellTop { get; }

    [ObservableProperty]
    private bool _hasEnemiesAtBase;

    [ObservableProperty]
    private string _enemiesAtBaseText = "";

    // ───────────── Infos de la partie ─────────────

    [ObservableProperty]
    private int _baseHealth;

    [ObservableProperty]
    private int _gold;

    [ObservableProperty]
    private string _waveText = "";

    [ObservableProperty]
    private string _statusText = "";

    [ObservableProperty]
    private bool _canStart = true;

    // ───────────── Magasin ─────────────

    public ObservableCollection<TowerStockViewModel> Stock { get; } = new();

    // La tour choisie dans la liste en haut à droite
    [ObservableProperty]
    private TowerStockViewModel? _selectedStock;

    // ───────────── Tour sélectionnée (panneau magenta) ─────────────

    public IReadOnlyList<ITargetingStrategy> Strategies => TargetingStrategies.All;

    [ObservableProperty]
    private TowerViewModel? _selectedTower;

    // ───────────── Godmode ─────────────

    // Diamètre du cercle en pixels : 2 × 2,5 cases × 40 px = 200 px
    public double GodModeSize => 2 * GodModeZone.Radius * EnemyViewModel.CellSize;

    [ObservableProperty]
    private bool _canUseGodMode;

    [ObservableProperty]
    private string _godModeText = "Godmode";

    // Visée : le cercle suit la souris jusqu'au clic
    [ObservableProperty]
    private bool _isAimingGodMode;

    [ObservableProperty]
    private bool _isAimVisible;

    [ObservableProperty]
    private double _aimLeft;

    [ObservableProperty]
    private double _aimTop;

    // Zone active, posée sur la carte
    [ObservableProperty]
    private bool _hasGodModeZone;

    [ObservableProperty]
    private double _godModeLeft;

    [ObservableProperty]
    private double _godModeTop;

    // ───────────── Fin de partie et scores ─────────────

    public ObservableCollection<HighScoreViewModel> HighScores { get; } = new();

    [ObservableProperty]
    private bool _isGameOver;

    [ObservableProperty]
    private bool _canSaveScore;

    [ObservableProperty]
    private string _playerName = "Joueur";

    // ───────────── Commandes (boutons) ─────────────
    // [RelayCommand] génère la propriété XxxCommand utilisée dans le XAML

    // Bouton « Lancer le jeu »
    [RelayCommand]
    private void StartGame()
    {
        _game.Start();
        RefreshStatus();
    }

    [RelayCommand]
    private void UpgradeSelected()
    {
        if (SelectedTower is null) return;
        if (!_game.UpgradeTower(SelectedTower.Tower)) return;   // pas assez d'or ou niveau max

        SelectedTower.NotifyStatsChanged();
        Gold = _game.Gold;
    }

    [RelayCommand]
    private void SellSelected()
    {
        if (SelectedTower is null) return;
        if (!_game.SellTower(SelectedTower.Tower)) return;      // le canon ne se vend pas

        Towers.Remove(SelectedTower);   // la tour disparaît de l'écran
        SelectedTower = null;           // le panneau se cache
        Gold = _game.Gold;
    }

    // Bouton « Recommencer » : nouvelle partie sans relancer l'application
    [RelayCommand]
    private void RestartGame()
    {
        _game = CreateGame();
        ResetView();
    }

    // Bouton « Enregistrer » : une seule fois par partie
    [RelayCommand]
    private void SaveScore()
    {
        if (!CanSaveScore) return;

        string name = string.IsNullOrWhiteSpace(PlayerName) ? "Joueur" : PlayerName.Trim();
        HighScore score = _game.CreateHighScore(name);
        _highScores.Add(score);

        CanSaveScore = false;
        RefreshHighScores(score);
    }

    // Bouton « Godmode »
    [RelayCommand]
    private void ToggleGodMode()
    {
        if (!_game.CanUseGodMode) return;

        IsAimingGodMode = !IsAimingGodMode;
        IsAimVisible = false;   // le cercle apparaît au prochain mouvement de souris
        RefreshGodMode();
    }

    // ───────────── Appelée par la vue ─────────────

    // Clic sur une case
    public void OnCellClicked(CellViewModel cell)
    {
        // Une tour est déjà sur cette case : on la sélectionne au lieu de construire
        TowerViewModel? existing = Towers.FirstOrDefault(t => t.Tower.Position == cell.Position);
        if (existing is not null)
        {
            SelectTower(existing);
            return;
        }

        if (SelectedStock is null || _game.IsOver) return;

        Tower? tower = _game.BuildTower(cell.Position, SelectedStock.Type);
        if (tower is null) return;   // pas assez d'or, case occupée ou non constructible

        var towerVm = new TowerViewModel(tower);
        Towers.Add(towerVm);
        SelectTower(towerVm);
        Gold = _game.Gold;
    }

    // La souris bouge sur la carte (x, y en pixels depuis le coin haut-gauche)
    public void OnMapPointerMoved(double x, double y)
    {
        IsAimVisible = IsAimingGodMode;
        AimLeft = x - GodModeSize / 2;   // on centre le cercle sur la souris
        AimTop = y - GodModeSize / 2;
    }

    public void OnMapPointerExited()
    {
        IsAimVisible = false;
    }

    // Clic sur la carte. Renvoie true si le clic a servi à poser la zone
    // (dans ce cas, on ne construit rien et on ne sélectionne rien).
    public bool TryPlaceGodMode(double x, double y)
    {
        if (!IsAimingGodMode) return false;

        // Pixels -> cases. Le centre de la case (0, 0) est à 20 px, d'où le - 0.5
        var center = new Position(x / EnemyViewModel.CellSize - 0.5,
                                  y / EnemyViewModel.CellSize - 0.5);
        _game.ActivateGodMode(center);

        IsAimingGodMode = false;
        IsAimVisible = false;
        RefreshGodMode();
        return true;
    }

    // ───────────── Création / remise à zéro d'une partie ─────────────

    // Nouvelle partie : même carte, vagues relues, canon de la base installé
    private Game CreateGame()
    {
        var game = new Game(_map, baseHealth: 20, startingGold: 100, waves: WaveLoader.FromFile(_wavesPath));
        game.InstallBaseCannon(damage: 20, range: 1.5, cooldown: 1.0);
        return game;
    }

    // Remet l'écran dans l'état d'une partie qui n'a pas encore commencé
    private void ResetView()
    {
        Enemies.Clear();
        BurningZones.Clear();
        Towers.Clear();
        Towers.Add(new TowerViewModel(_game.BaseCannon!));   // le canon de la base

        SelectedTower = null;
        IsAimingGodMode = false;
        IsAimVisible = false;
        IsGameOver = false;
        CanSaveScore = false;
        HasEnemiesAtBase = false;
        BaseHealth = _game.BaseHealth;
        Gold = _game.Gold;

        RefreshStatus();
        RefreshHighScores(null);
        RefreshGodMode();
    }

    // ───────────── Boucle de jeu ─────────────

    private void OnTick(object? sender, EventArgs e)
    {
        double now = _stopwatch.Elapsed.TotalSeconds;
        double delta = now - _lastTime;
        _lastTime = now;

        _game.Update(delta);   // toute la logique reste dans Core

        // Synchroniser les ViewModels avec le modèle
        SyncEnemies();
        foreach (TowerViewModel tower in Towers)
            tower.Refresh();              // affiche ou cache le trait de tir
        SyncBurningZones();

        int atBase = _game.EnemiesAtBase;
        HasEnemiesAtBase = atBase > 0;
        EnemiesAtBaseText = $"×{atBase}";
        BaseHealth = _game.BaseHealth;
        Gold = _game.Gold;

        // La partie vient de se terminer : on affiche le panneau des scores
        if (_game.IsOver && !IsGameOver)
        {
            IsGameOver = true;
            CanSaveScore = true;
        }
        RefreshStatus();
        RefreshGodMode();
    }

    private void SyncEnemies()
    {
        for (int i = Enemies.Count - 1; i >= 0; i--)
        {
            if (!_game.Enemies.Contains(Enemies[i].Enemy))
                Enemies.RemoveAt(i);      // l'ennemi est mort
            else
                Enemies[i].Refresh();     // il bouge : on recalcule Left/Top
        }

        foreach (Enemy enemy in _game.Enemies)
            if (!Enemies.Any(vm => vm.Enemy == enemy))
                Enemies.Add(new EnemyViewModel(enemy));   // nouvel ennemi
    }

    // Zones de feu : on retire celles qui sont finies, on ajoute les nouvelles
    private void SyncBurningZones()
    {
        var zones = _game.BurningZones.ToList();
        for (int i = BurningZones.Count - 1; i >= 0; i--)
            if (!zones.Contains(BurningZones[i].Zone))
                BurningZones.RemoveAt(i);

        foreach (BurningZone zone in zones)
            if (!BurningZones.Any(vm => vm.Zone == zone))
                BurningZones.Add(new BurningZoneViewModel(zone));
    }

    // ───────────── Méthodes privées ─────────────

    // Textes affichés au-dessus de la carte
    private void RefreshStatus()
    {
        WaveText = $"Vague {_game.WaveNumber} / {_game.WaveCount}";
        CanStart = _game.State == GameState.NotStarted;

        StatusText = _game.State switch
        {
            GameState.NotStarted => "Pose tes tours, puis lance le jeu.",
            GameState.Won => $"Victoire ! Les {_game.WaveCount} vagues sont repoussées.",
            GameState.Lost => "Défaite : la base est détruite.",
            _ when _game.IsBetweenWaves => $"Prochaine vague dans {Math.Ceiling(_game.TimeBeforeNextWave)} s",
            _ => ""
        };
    }

    private void RefreshHighScores(HighScore? highlight)
    {
        HighScores.Clear();
        for (int i = 0; i < _highScores.Scores.Count; i++)
        {
            HighScore score = _highScores.Scores[i];
            HighScores.Add(new HighScoreViewModel(i + 1, score, score == highlight));
        }
    }

    private void SelectTower(TowerViewModel tower)
    {
        if (SelectedTower is not null)
            SelectedTower.IsSelected = false;   // l'ancienne n'est plus en surbrillance
        SelectedTower = tower;
        tower.IsSelected = true;
    }

    private void RefreshGodMode()
    {
        CanUseGodMode = _game.CanUseGodMode;
        if (!CanUseGodMode)
        {
            IsAimingGodMode = false;   // ex. : la partie vient de se terminer
            IsAimVisible = false;
        }

        GodModeZone? zone = _game.GodMode;
        HasGodModeZone = zone is not null;
        if (zone is not null)
        {
            // Cases -> pixels : l'inverse de TryPlaceGodMode
            GodModeLeft = (zone.Center.X + 0.5) * EnemyViewModel.CellSize - GodModeSize / 2;
            GodModeTop = (zone.Center.Y + 0.5) * EnemyViewModel.CellSize - GodModeSize / 2;
        }

        GodModeText = zone is not null ? $"Godmode actif : {Math.Ceiling(zone.TimeLeft)} s"
            : _game.GodModeUsed ? "Godmode utilisé"
            : IsAimingGodMode ? "Clique sur la carte"
            : "Godmode";
    }
}
