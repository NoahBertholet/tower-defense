namespace TowerDefense.Core.Scores;

// Les 10 meilleures parties, toujours triées
public class HighScoreTable
{
    public const int MaxEntries = 10;

    private readonly IHighScoreRepository _repository;
    private readonly List<HighScore> _scores;

    public HighScoreTable(IHighScoreRepository repository)
    {
        _repository = repository;
        _scores = repository.Load().ToList();
        _scores.Sort();   // utilise HighScore.CompareTo
    }

    public IReadOnlyList<HighScore> Scores => _scores;

    // Ajoute la partie, garde les 10 meilleures et sauvegarde.
    // Renvoie le rang (1 = premier), ou 0 si la partie n'entre pas dans le top 10.
    public int Add(HighScore score)
    {
        _scores.Add(score);
        _scores.Sort();
        if (_scores.Count > MaxEntries)
            _scores.RemoveRange(MaxEntries, _scores.Count - MaxEntries);

        _repository.Save(_scores);
        return _scores.IndexOf(score) + 1;   // IndexOf renvoie -1 si absent, donc 0
    }
}