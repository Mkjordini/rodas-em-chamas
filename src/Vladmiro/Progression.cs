using System.Text.Json;
using System.Text.Json.Serialization;

namespace Vladmiro;

public sealed class ArcadeProgression
{
    public const int SaveVersion = 1;
    public int Version { get; set; } = SaveVersion;
    public int GoldenGears { get; set; }
    public int Victories { get; set; }
    public int Runs { get; set; }
    public int BestScore { get; set; }
    public Dictionary<int, float> BestStageSeconds { get; set; } = new();
    public HashSet<int> Unlocked { get; set; } = new() { 0 };
    public HashSet<string> DiscoveredSynergies { get; set; } = new();
    public HashSet<string> CompletedChallenges { get; set; } = new();
    public Dictionary<int, float> TimeTrialBestSeconds { get; set; } = new();
    public bool CompleteChallenge(string id)
    {
        CompletedChallenges ??= new();
        if (string.IsNullOrWhiteSpace(id) || !CompletedChallenges.Add(id)) return false;
        Save();
        return true;
    }
    public bool RecordTimeTrial(int stage, float seconds)
    {
        if (stage is < 1 or > 4 || !float.IsFinite(seconds) || seconds <= 0) return false;
        TimeTrialBestSeconds ??= new();
        if (TimeTrialBestSeconds.TryGetValue(stage, out float best) && best <= seconds) return false;
        TimeTrialBestSeconds[stage] = seconds;
        Save();
        return true;
    }
    public bool RecordSynergy(string synergy)
    {
        DiscoveredSynergies ??= new();
        if (string.IsNullOrWhiteSpace(synergy) || !DiscoveredSynergies.Add(synergy)) return false;
        Save();
        return true;
    }

    public bool RecordStage(int stage, float seconds)
    {
        if (stage is < 1 or > 4 || !float.IsFinite(seconds) || seconds <= 0) return false;
        if (BestStageSeconds.TryGetValue(stage, out float best) && best <= seconds) return false;
        BestStageSeconds[stage] = seconds;
        Save();
        return true;
    }

    [JsonIgnore]
    public bool HasSave => File.Exists(SavePath);

    private static string SavePath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RodaEmChamas", "save.json");

    public static ArcadeProgression Load()
    {
        try
        {
            if (!File.Exists(SavePath)) return new();
            return ReadSave(File.ReadAllText(SavePath));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return new();
        }
    }

    internal static ArcadeProgression ReadSave(string json)
    {
        var progress = JsonSerializer.Deserialize<ArcadeProgression>(json, SaveOptions) ?? new();

        if (progress.Version > SaveVersion)
        {
            // Save de versão futura: preserva campos conhecidos, ignora desconhecidos
            return new();
        }

        progress.Unlocked ??= new();
        progress.DiscoveredSynergies ??= new();
        progress.CompletedChallenges ??= new();
        progress.TimeTrialBestSeconds ??= new();
        foreach (int s in progress.TimeTrialBestSeconds
            .Where(r => r.Key is < 1 or > 4 || !float.IsFinite(r.Value) || r.Value <= 0)
            .Select(r => r.Key).ToArray())
            progress.TimeTrialBestSeconds.Remove(s);
        progress.Unlocked.RemoveWhere(i => i < 0 || i > 6);
        progress.Unlocked.Add(0);
        progress.GoldenGears = Math.Max(0, progress.GoldenGears);
        progress.BestScore = Math.Max(0, progress.BestScore);
        progress.BestStageSeconds ??= new();
        foreach (int stage in progress.BestStageSeconds
            .Where(record => record.Key is < 1 or > 4 || !float.IsFinite(record.Value) || record.Value <= 0)
            .Select(record => record.Key).ToArray())
            progress.BestStageSeconds.Remove(stage);

        progress.Version = SaveVersion;
        return progress;
    }

    private static readonly JsonSerializerOptions SaveOptions = new()
    {
        WriteIndented = false,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public void Save()
    {
        Version = SaveVersion;
        string temporary = SavePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SavePath)!);
            File.WriteAllText(temporary, JsonSerializer.Serialize(this, SaveOptions));
            File.Move(temporary, SavePath, true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Falha ao salvar: {ex.Message}");
            try { File.Delete(temporary); }
            catch (Exception cleanup) when (cleanup is IOException or UnauthorizedAccessException) { }
        }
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
}

public record ArcadePart(string Name, string Slot, float Speed, float Repair, bool Rare = false, string Detail = "");

public static class Catalog
{
    public static readonly ArcadePart[] Parts = {
        new("Motor Turbo", "Motor", 40, 0),
        new("Chassi Reforcado", "Chassi", 0, 35),
        new("Nitro Duplo", "Propulsor", 65, 0, false, "Impulso +30%, recarga -20%"),
        new("Bobina Tesla", "Nucleo", 15, 0),
        new("Buzina Sonica", "Buzina", 10, 0),
        new("Rodas Igneas", "Rodas", 0, 0, false, "+15% vel. e giro no drift"),
        new("Bateria Solar", "Bateria", 20, 10),
        new("Escudo Cosmico", "Acessorio", 0, 50, true),
        new("Ima de Sucata", "Coletor", 0, 0, false, "Coleta mais longe"),
        new("Parachoque de Molas", "Defesa", 0, 0, true, "Amortece impactos"),
        new("Oleo Reaproveitado", "Fluido", 0, 0, false, "Aderencia no oleo"),
        new("Volante Aliviado", "Direcao", 0, 0, true, "Curvas mais rapidas"),
        new("Kit de Reparo", "Consumivel", 0, 0, false, "Recupera 50% da integridade"),
        new("Adesivo Turbo", "Consumivel", 0, 0, false, "Impulso imediato de curta duracao"),
        new("Lata de Oleo", "Consumivel", 0, 0, false, "Reduz atrito em zonas oleosas"),
        new("Parachoque Pesado", "Impacto", 0, 0, true, "Mais dano no impulso")
    };

    public static readonly string[] Tracks = { "Circuito da Cidade", "Pista da Fabrica", "Circuito Infernal", "Pista da Fortaleza" };
    public static readonly string[] Bosses = { "Entregador Supremo", "Engrenagem Viva", "Pelotao Fantasma", "Rei do Pedal" };

    public static string Synergy(int model, IEnumerable<ArcadePart> parts)
    {
        var names = parts.Select(p => p.Name).ToHashSet();
        if (model == 1 && names.Contains("Rodas Igneas")) return "Asfalto em Chamas";
        if (model == 2 && names.Contains("Bobina Tesla")) return "Curto-Circuito";
        if (model == 3 && names.Contains("Parachoque Pesado")) return "Impacto Eletrico";
        if (model == 4 && names.Contains("Nitro Duplo")) return "Rastro de Asfalto";
        if (model == 5 && names.Contains("Buzina Sonica")) return "Buraco Negro Portatil";
        if (model == 6 && names.Contains("Escudo Cosmico")) return "Zero Absoluto";
        return "";
    }

    public static readonly (string Name, int Model, string Part)[] SynergyCatalog =
    [
        ("Asfalto em Chamas", 1, "Rodas Igneas"),
        ("Curto-Circuito", 2, "Bobina Tesla"),
        ("Impacto Eletrico", 3, "Parachoque Pesado"),
        ("Rastro de Asfalto", 4, "Nitro Duplo"),
        ("Buraco Negro Portatil", 5, "Buzina Sonica"),
        ("Zero Absoluto", 6, "Escudo Cosmico")
    ];

    public static string SynergyDescription(string synergy) => synergy switch
    {
        "Asfalto em Chamas" => "Rodas Igneas deixam rastro de fogo que danifica rivais",
        "Curto-Circuito" => "Raios atingem rivais proximos durante o derrape",
        "Impacto Eletrico" => "Colisoes com rivais causam dano em area",
        "Rastro de Asfalto" => "Impulso deixa rastro de fogo azul",
        "Buraco Negro Portatil" => "Buzina sonica atrai e danifica rivais",
        "Zero Absoluto" => "Escudo Cosmico bloqueia dano em area",
        _ => ""
    };
}
