using System.Text.Json;

namespace TowerDefense.Core.Scores;

// Range les scores dans un fichier JSON
public class JsonHighScoreRepository : IHighScoreRepository
{
    // %AppData%\TowerDefense\highscores.json
    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "TowerDefense", "highscores.json");

    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };
    private readonly string _filePath;

    public JsonHighScoreRepository(string filePath)
    {
        _filePath = filePath;
    }

    public IReadOnlyList<HighScore> Load()
    {
        if (!File.Exists(_filePath)) return new List<HighScore>();   // première partie

        try
        {
            string json = File.ReadAllText(_filePath);
            return JsonSerializer.Deserialize<List<HighScore>>(json, Options) ?? new List<HighScore>();
        }
        catch (JsonException)
        {
            return new List<HighScore>();   // fichier abîmé : on repart de zéro plutôt que planter
        }
    }

    public void Save(IReadOnlyList<HighScore> scores)
    {
        string? folder = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(folder))
            Directory.CreateDirectory(folder);   // ne fait rien si le dossier existe déjà

        File.WriteAllText(_filePath, JsonSerializer.Serialize(scores, Options));
    }
}