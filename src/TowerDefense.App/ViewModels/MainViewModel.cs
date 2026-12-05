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

    [ObservableProperty]
    private int _baseHealth;

    public MainViewModel()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Maps", "level1.txt");
        Map map = MapLoader.FromFile(path);

        Columns = map.Columns;
        for (int r = 0; r < map.Rows; r++)
            for (int c = 0; c < map.Columns; c++)
                Cells.Add(new CellViewModel(map.GetCell(new GridPosition(r, c))));

        _game = new Game(map, baseHealth: 10);
        _game.InstallBaseCannon(damage: 2, range: 1.5, cooldown: 1.0);   // le canon de la base
        BaseHealth = _game.BaseHealth;

        // Un seul ennemi pour tester l'affichage (les vagues viendront plus tard)
        Enemy first = _game.SpawnEnemy(speed: 1.5, health: 10, damage: 1, attackCooldown: 1.0);
        Enemies.Add(new EnemyViewModel(first));

        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        _timer.Tick += OnTick;
        _stopwatch.Start();
        _timer.Start();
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

        BaseHealth = _game.BaseHealth;
    }
}
