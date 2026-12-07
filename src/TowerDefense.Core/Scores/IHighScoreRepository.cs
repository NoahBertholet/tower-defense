namespace TowerDefense.Core.Scores;

// Où sont rangés les scores ? Le reste du jeu ne le sait pas : il passe par cette interface.
// (inversion des dépendances : on peut changer de stockage ou tester sans fichier)
public interface IHighScoreRepository
{
    IReadOnlyList<HighScore> Load();
    void Save(IReadOnlyList<HighScore> scores);
}
