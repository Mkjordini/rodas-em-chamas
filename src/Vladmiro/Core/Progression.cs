using System.Text.Json;
using Vladmiro.Core;

namespace Vladmiro.Core;

public sealed class Progression
{
    public int GoldenGears { get; set; }
    public int Victories { get; set; }
    public int Runs { get; set; }
    public HashSet<int> Unlocked { get; set; } = new() { 0 };
    public Dictionary<string, int> PartUnlocks { get; set; } = new();
    public Dictionary<string, int> Stats { get; set; } = new();
    public int TotalPlayTimeSeconds { get; set; }
    public int HighestStageReached { get; set; }
    public int HighestScore { get; set; }

    private static string SavePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "RodaEmChamas", "save.json");

    public static Progression Load()
    {
        try
        {
            var json = File.ReadAllText(SavePath);
            var progress = JsonSerializer.Deserialize<Progression>(json) ?? new Progression();
            progress.Unlocked ??= new HashSet<int>();
            progress.Unlocked.RemoveWhere(i => i < 0 || i > 6);
            progress.Unlocked.Add(0);
            progress.GoldenGears = Math.Max(0, progress.GoldenGears);
            progress.PartUnlocks ??= new();
            progress.Stats ??= new();
            return progress;
        }
        catch (IOException) { return new Progression(); }
        catch (UnauthorizedAccessException) { return new Progression(); }
        catch (JsonException) { return new Progression(); }
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SavePath)!);
            var json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(SavePath + ".tmp", json);
            File.Move(SavePath + ".tmp", SavePath, true);
        }
        catch (IOException ex) { Console.Error.WriteLine($"Save failed: {ex.Message}"); }
        catch (UnauthorizedAccessException ex) { Console.Error.WriteLine($"Save failed: {ex.Message}"); }
    }

    public bool Unlock(int model)
    {
        if (model < 1 || model > 6 || Unlocked.Contains(model)) return false;
        int cost = model * 3;
        if (GoldenGears < cost) return false;
        GoldenGears -= cost;
        Unlocked.Add(model);
        Save();
        return true;
    }

    public bool IsUnlocked(ChairType chair) => Unlocked.Contains((int)chair);

    public bool IsChairUnlocked(ChairType chair) => IsUnlocked(chair);

    public bool UnlockChair(ChairType chair, int cost)
    {
        if (IsChairUnlocked(chair) || GoldenGears < cost) return false;
        GoldenGears -= cost;
        Unlocked.Add((int)chair);
        Save();
        return true;
    }

    public void AddStat(string key, int value)
    {
        Stats[key] = Stats.GetValueOrDefault(key, 0) + value;
    }

    public int GetStat(string key) => Stats.GetValueOrDefault(key, 0);
}