using System.Text.Json;
namespace Vladmiro;

public sealed class Progression
{
    public int GoldenGears { get; set; }
    public int Victories { get; set; }
    public int Runs { get; set; }
    public HashSet<int> Unlocked { get; set; } = new() { 0 };
    private static string SavePath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"RodaEmChamas","save.json");
    public static Progression Load()
    {
        try {
            var progress=JsonSerializer.Deserialize<Progression>(File.ReadAllText(SavePath)) ?? new();
            progress.Unlocked ??= new();
            progress.Unlocked.RemoveWhere(i=>i<0 || i>6);
            progress.Unlocked.Add(0);
            progress.GoldenGears=Math.Max(0,progress.GoldenGears);
            return progress;
        }
        catch (IOException) { return new(); }
        catch (UnauthorizedAccessException) { return new(); }
        catch (JsonException) { return new(); }
    }
    public void Save()
    {
        try {
        Directory.CreateDirectory(Path.GetDirectoryName(SavePath)!);
        File.WriteAllText(SavePath+".tmp",JsonSerializer.Serialize(this));
        File.Move(SavePath+".tmp",SavePath,true);
        } catch(IOException ex) { Console.Error.WriteLine(ex.Message); }
        catch(UnauthorizedAccessException ex) { Console.Error.WriteLine(ex.Message); }
    }
    public bool Unlock(int model)
    {
        if(model<1 || model>6 || Unlocked.Contains(model)) return false;
        int cost=model*3;
        if(GoldenGears<cost) return false;
        GoldenGears-=cost; Unlocked.Add(model); Save(); return true;
    }
}
public record Part(string Name,string Slot,float Speed,float Repair);
public static class Catalog
{
    public static readonly Part[] Parts = {
        new("Motor Turbo","Motor",40,0), new("Chassi Reforcado","Chassi",0,35),
        new("Nitro Duplo","Propulsor",65,0), new("Bobina Tesla","Nucleo",15,0),
        new("Buzina Sonica","Buzina",10,0), new("Rodas Igneas","Rodas",30,0),
        new("Bateria Solar","Bateria",20,10), new("Escudo Cosmico","Acessorio",0,50)
    };
    public static string Synergy(int model,IEnumerable<Part> parts)
    {
        var names=parts.Select(p=>p.Name).ToHashSet();
        if(model==2 && names.Contains("Bobina Tesla")) return "Curto-Circuito";
        if(model==4 && names.Contains("Nitro Duplo")) return "Rastro de Asfalto";
        if(model==5 && names.Contains("Buzina Sonica")) return "Buraco Negro Portatil";
        return "";
    }
    public static readonly string[] Biomes={"Cidade Abandonada","Fabrica de Bicicletas","Inferno das Pedaladas","Fortaleza"};
    public static readonly string[] Bosses={"Entregador Supremo","Engrenagem Viva","Pelotao Fantasma","Rei do Pedal"};
}
