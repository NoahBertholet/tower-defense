namespace TowerDefense.Core;

public enum GameState
{
    NotStarted,   // avant le clic sur « Lancer le jeu » : on peut déjà poser des tours
    Playing,      // les vagues s'enchaînent
    Won,          // la dernière vague est vaincue
    Lost          // la base est détruite
}
