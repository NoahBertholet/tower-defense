using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using TowerDefense.App.ViewModels;

namespace TowerDefense.App.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    // La vue ne fait que transmettre : la décision est prise dans le ViewModel
    private void OnCellTapped(object? sender, TappedEventArgs e)
    {
        if (DataContext is not MainViewModel vm) return;

        Point p = e.GetPosition(MapPanel);           // position en pixels sur la carte
        if (vm.TryPlaceGodMode(p.X, p.Y)) return;    // en mode visée : on pose la zone

        if (sender is Control { DataContext: CellViewModel cell })
            vm.OnCellClicked(cell);
    }

    private void OnMapPointerMoved(object? sender, PointerEventArgs e)
    {
        if (DataContext is not MainViewModel vm) return;

        Point p = e.GetPosition(MapPanel);
        vm.OnMapPointerMoved(p.X, p.Y);
    }

    private void OnMapPointerExited(object? sender, PointerEventArgs e)
    {
        if (DataContext is MainViewModel vm)
            vm.OnMapPointerExited();
    }
}
