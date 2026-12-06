using CommunityToolkit.Mvvm.ComponentModel;
using TowerDefense.Core;
using TowerDefense.Core.Towers;

namespace TowerDefense.App.ViewModels;

// Une ligne de la liste « Tours à bâtir »
public partial class TowerStockViewModel : ViewModelBase
{


    public TowerStockViewModel(TowerType type)
    {

        Type = type;

    }

    public TowerType Type { get; }
    public string Name => Type.Name;
    public string Details =>
        $"Dégâts {Type.Damage} · Portée {Type.Range} · {1 / Type.Cooldown:0.#} tir/s";

    public int Cost => Type.Cost;
}
