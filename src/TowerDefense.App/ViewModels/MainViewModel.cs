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
using TowerDefense.Core.Towers;
using TowerDefense.Core.Waves;
using TowerDefense.Core.Towers.Targeting;
using TowerDefense.Core.Scores;

namespace TowerDefense.App.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    private readonly Game _game;
    private readonly DispatcherTimer _timer;
    private readonly Stopwatch _stopwatch = new();
    private double _lastTime;

    public int Columns { get; }
    public ObservableCollection<CellViewModel> Cells { get; } = new();
    public ObservableCollection<EnemyViewModel> Enemies { get; } = new();
    public ObservableCollection<TowerViewModel> Towers { get; } = new();
    public ObservableCollection<BurningZoneViewModel> BurningZones { get; } = new();
    public ObservableCollection<TowerStockViewModel> Stock { get; } = new();

    [ObservableProperty]
    private int _baseHealth;

    [ObservableProperty]
    private int _gold;

    // Vagues et état de la partie
    [ObservableProperty]
    private string _waveText = "";

    [ObservableProperty]
    private string _statusText = "";

    [ObservableProperty]
    private bool _canStart = true;

    // La tour choisie dans la liste en haut à droite
    [ObservableProperty]
    private TowerStockViewModel? _selectedStock;

    public IReadOnlyList<ITargetingStrategy> Strategies => TargetingStrategies.All;

    [ObservableProperty]
    private TowerViewModel? _selectedTower;

    // Compteur affiché sur la case où les ennemis frappent la base
    public double StopCellLeft { get; }
    public double StopCellTop { get; }

    [ObservableProperty]
    private bool _hasEnemiesAtBase;

    [ObservableProperty]
    private string _enemiesAtBaseText = "";

    public ObservableCollection<HighScoreViewModel> HighScores { get; } = new();
    private readonly HighScoreTable _highScores = new(new JsonHighScoreRepository(JsonHighScoreRepository.DefaultPath));

    [ObservableProperty]
    private bool _isGameOver;

    [ObservableProperty]
    private bool _canSaveScore;

    [ObservableProperty]
    private string _playerName = "Joueur";

    public MainViewModel()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Maps", "level1.txt");
        Map map = MapLoader.FromFile(path);

        Columns = map.Columns;
        for (int r = 0; r < map.Rows; r++)
            for (int c = 0; c < map.Columns; c++)
            {
                var position = new GridPosition(r, c);
                Cells.Add(new CellViewModel(position, map.GetCell(position)));
            }

        string wavesPath = Path.Combine(AppContext.BaseDirectory, "Maps", "waves.txt");
        _game = new Game(map, baseHealth: 20, startingGold: 100, waves: WaveLoader.FromFile(wavesPath));


        StopCellLeft = _game.StopCell.Column * EnemyViewModel.CellSize + 22;
        StopCellTop = _game.StopCell.Row * EnemyViewModel.CellSize + 22;
        BaseHealth = _game.BaseHealth;
        Gold = _game.Gold;


        // Le canon de la base
        Tower cannon = _game.InstallBaseCannon(damage: 20, range: 1.5, cooldown: 1.0);
        Towers.Add(new TowerViewModel(cannon));

        // Les tours du magasin
        foreach (TowerType type in TowerType.All)
            Stock.Add(new TowerStockViewModel(type));
        SelectedStock = Stock.FirstOrDefault();

        RefreshStatus();


        RefreshHighScores(null);

        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        _timer.Tick += OnTick;
        _stopwatch.Start();
        _timer.Start();
    }

    // Bouton « Lancer le jeu » : [RelayCommand] génère la propriété StartGameCommand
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

    // Appelée par la vue quand on clique sur une case
    public void OnCellClicked(CellViewModel cell)
    {
        // Une tour est déjà sur cette case : on la sélectionne au lieu de construire
        TowerViewModel? existing = Towers.FirstOrDefault(t => t.Tower.Position == cell.Position);
        if (existing is not null)
        {
            SelectTower(existing);
            return;
        }
        if (SelectedStock is null) return;
        if (_game.IsOver) return;   // partie terminée

        Tower? tower = _game.BuildTower(cell.Position, SelectedStock.Type);
        if (tower is null) return;   // pas de stock, case occupée ou non constructible

        var towerVm = new TowerViewModel(tower);
        Towers.Add(towerVm);
        SelectTower(towerVm);
        Gold = _game.Gold;

    }

    private void OnTick(object? sender, EventArgs e)
    {
        double now = _stopwatch.Elapsed.TotalSeconds;
        double delta = now - _lastTime;
        _lastTime = now;

        _game.Update(delta);   // toute la logique reste dans Core

        // Synchroniser les ViewModels avec le modèle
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

        foreach (TowerViewModel tower in Towers)
            tower.Refresh();              // affiche ou cache le trait de tir

        // Zones de feu : on retire celles qui sont finies, on ajoute les nouvelles
        var zones = _game.BurningZones.ToList();
        for (int i = BurningZones.Count - 1; i >= 0; i--)
            if (!zones.Contains(BurningZones[i].Zone))
                BurningZones.RemoveAt(i);
        foreach (BurningZone zone in zones)
            if (!BurningZones.Any(vm => vm.Zone == zone))
                BurningZones.Add(new BurningZoneViewModel(zone));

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
    }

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
}