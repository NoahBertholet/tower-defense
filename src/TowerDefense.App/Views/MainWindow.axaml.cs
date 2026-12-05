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

    // La vue ne fait que transmettre le clic : la décision est prise dans le ViewModel
    private void OnCellTapped(object? sender, TappedEventArgs e)
    {
        if (sender is Control { DataContext: CellViewModel cell } && DataContext is MainViewModel vm)
            vm.OnCellClicked(cell);
    }
}
