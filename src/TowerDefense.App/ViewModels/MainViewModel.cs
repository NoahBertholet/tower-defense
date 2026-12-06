using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using TowerDefense.Core;
using TowerDefense.Core.Enemies;
using TowerDefense.Core.Maps;
using TowerDefense.Core.Towers;

namespace TowerDefense.App.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    private const double SpawnInterval = 2.0;   // un ennemi toutes les 2 s (temporaire, avant les vagues)
    private const int MaxEnemies = 20;

    private readonly Game _game;
    private readonly DispatcherTimer _timer;
    private readonly Stopwatch _stopwatch = new();
    private double _lastTime;
    private double _spawnTimer;
    private int _spawnedCount;

    public int Columns { get; }
    public ObservableCollection<CellViewModel> Cells { get; } = new();
    public ObservableCollection<EnemyViewModel> Enemies { get; } = new();
    public ObservableCollection<TowerViewModel> Towers { get; } = new();
    public ObservableCollection<TowerStockViewModel> Stock { get; } = new();

    [ObservableProperty]
    private int _baseHealth;

    // La tour choisie dans la liste en haut à droite
    [ObservableProperty]
    private TowerStockViewModel? _selectedStock;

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

        _game = new Game(map, baseHealth: 20);
        BaseHealth = _game.BaseHealth;

        // Le canon de la base
        Tower cannon = _game.InstallBaseCannon(damage: 20, range: 1.5, cooldown: 1.0);
        Towers.Add(new TowerViewModel(cannon));

        // Les tours qu'il reste à bâtir
        _game.AddToStock(TowerType.Archer, 3);
        _game.AddToStock(TowerType.Frost, 2);
        _game.AddToStock(TowerType.Mortier, 1);
        foreach (TowerType type in _game.Stock.Keys)
            Stock.Add(new TowerStockViewModel(_game, type));
        SelectedStock = Stock.FirstOrDefault();

        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        _timer.Tick += OnTick;
        _stopwatch.Start();
        _timer.Start();
    }

    // Appelée par la vue quand on clique sur une case
    public void OnCellClicked(CellViewModel cell)
    {
        if (SelectedStock is null) return;

        Tower? tower = _game.BuildTower(cell.Position, SelectedStock.Type);
        if (tower is null) return;   // pas de stock, case occupée ou non constructible

        Towers.Add(new TowerViewModel(tower));
        SelectedStock.Refresh();
    }

    private void OnTick(object? sender, EventArgs e)
    {
        double now = _stopwatch.Elapsed.TotalSeconds;
        double delta = now - _lastTime;
        _lastTime = now;

        SpawnEnemies(delta);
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

        BaseHealth = _game.BaseHealth;
    }

    private void SpawnEnemies(double delta)
    {
        if (_spawnedCount >= MaxEnemies) return;

        _spawnTimer -= delta;
        if (_spawnTimer > 0) return;

        _game.SpawnEnemy(speed: 1.0, health: 60, damage: 1, attackCooldown: 1.0);
        _spawnedCount++;
        _spawnTimer = SpawnInterval;
    }
}
