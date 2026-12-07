using System;
using TowerDefense.Core.Scores;

namespace TowerDefense.App.ViewModels;

// Une ligne du tableau des scores
public class HighScoreViewModel : ViewModelBase
{
    public HighScoreViewModel(int rank, HighScore score, bool isNew)
    {
        Rank = rank;
        Score = score;
        IsNew = isNew;
    }

    public int Rank { get; }
    public HighScore Score { get; }
    public bool IsNew { get; }   // la partie qu'on vient d'enregistrer : en surbrillance

    public string Name => Score.Name;
    public int WavesWon => Score.WavesWon;
    public int Kills => Score.Kills;
    public string TimeText => TimeSpan.FromSeconds(Score.SecondsAlive).ToString(@"mm\:ss");
    public int GoldSpent => Score.GoldSpent;
}