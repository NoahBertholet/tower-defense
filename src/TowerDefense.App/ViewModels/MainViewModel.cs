using System;
using System.Collections.ObjectModel;
using System.IO;
using TowerDefense.Core.Maps;

namespace TowerDefense.App.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    public int Columns { get; }
    public ObservableCollection<CellViewModel> Cells { get; } = new();

    public MainViewModel()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Maps", "level1.txt");
        Map map = MapLoader.FromFile(path);

        Columns = map.Columns;
        for (int r = 0; r < map.Rows; r++)
            for (int c = 0; c < map.Columns; c++)
                Cells.Add(new CellViewModel(map.GetCell(new GridPosition(r, c))));
    }
}
