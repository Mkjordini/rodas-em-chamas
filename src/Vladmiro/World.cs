namespace Vladmiro;

public sealed class World
{
    public const int Width = 64, Height = 28;
    public bool[,] Floor { get; } = new bool[Width, Height];
    public (int X, int Y) Player { get; private set; }
    public (int X, int Y) Exit { get; private set; }
    public HashSet<(int X, int Y)> Parts { get; } = new();
    public HashSet<(int X, int Y)> Rivals { get; } = new();
    public int Score { get; private set; }
    public int Level { get; private set; }
    public int Turns { get; private set; }
    private readonly Random rng = new();
    public World() => Generate();
    private void Generate()
    {
        Level++;
        Array.Clear(Floor);
        Parts.Clear(); Rivals.Clear();
        var p = (X: Width / 2, Y: Height / 2);
        Player = p;
        for (int i = 0; i < 4500; i++)
        {
            Floor[p.X,p.Y] = true;
            var d = rng.Next(4);
            p = (Math.Clamp(p.X + (d == 0 ? 1 : d == 1 ? -1 : 0), 1, Width-2),
                 Math.Clamp(p.Y + (d == 2 ? 1 : d == 3 ? -1 : 0), 1, Height-2));
        }
        var cells = new List<(int X,int Y)>();
        for(int y=1;y<Height-1;y++)
            for(int x=1;x<Width-1;x++)
                if(Floor[x,y] && (x,y)!=Player) cells.Add((x,y));
        Exit = cells.OrderByDescending(c=>Math.Abs(c.X-Player.X)+Math.Abs(c.Y-Player.Y)).First();
        foreach(var c in cells.Where(c=>c!=Exit).OrderBy(_=>rng.Next()).Take(12)) Parts.Add(c);
        foreach(var c in cells.Where(c=>c!=Exit && !Parts.Contains(c)).OrderBy(_=>rng.Next()).Take(6)) Rivals.Add(c);
    }
    public void Move(int dx,int dy)
    {
        var next=(X:Player.X+dx,Y:Player.Y+dy);
        if(next.X<0 || next.Y<0 || next.X>=Width || next.Y>=Height || !Floor[next.X,next.Y]) return;
        Turns++;
        if(Rivals.Remove(next)) { Score+=2; return; }
        Player=next;
        if(Parts.Remove(next)) Score++;
        if(next==Exit) Generate();
    }
}
