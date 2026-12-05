using CommunityToolkit.Mvvm.ComponentModel;
using TowerDefense.Core;
using TowerDefense.Core.Towers;

namespace TowerDefense.App.ViewModels;

// Une ligne de la liste « Tours à bâtir »
public partial class TowerStockViewModel : ViewModelBase
{
    private readonly Game _game;

    public TowerStockViewModel(Game game, TowerType type)
    {
        _game = game;
        Type = type;
        Refresh();
    }

    public TowerType Type { get; }
    public string Name => Type.Name;
    public string Details =>
        $"Dégâts {Type.Damage} · Portée {Type.Range} · {1 / Type.Cooldown:0.#} tir/s";

    [ObservableProperty]
    private int _count;

    public void Refresh() => Count = _game.StockOf(Type);
}
