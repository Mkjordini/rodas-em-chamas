using SadConsole;
using SadRogue.Primitives;
using Vladmiro;

SadConsole.Game.Create(World.Width, World.Height + 4);
SadConsole.Game.Instance.OnStart = () =>
{
    var screen = new GameScreen();
    SadConsole.Game.Instance.Screen = screen;
    screen.IsFocused = true;
};
SadConsole.Game.Instance.Run();
SadConsole.Game.Instance.Dispose();

sealed class GameScreen : SadConsole.Console
{
    private readonly World world = new();
    public GameScreen() : base(World.Width, World.Height + 4) => DrawWorld();
    public override bool ProcessKeyboard(SadConsole.Input.Keyboard keyboard)
    {
        int dx=0,dy=0;
        if(keyboard.IsKeyPressed(SadConsole.Input.Keys.Left)) dx=-1;
        else if(keyboard.IsKeyPressed(SadConsole.Input.Keys.Right)) dx=1;
        else if(keyboard.IsKeyPressed(SadConsole.Input.Keys.Up)) dy=-1;
        else if(keyboard.IsKeyPressed(SadConsole.Input.Keys.Down)) dy=1;
        else return base.ProcessKeyboard(keyboard);
        world.Move(dx,dy);
        DrawWorld();
        return true;
    }
    private void DrawWorld()
    {
        Clear();
        for(int y=0;y<World.Height;y++)
            for(int x=0;x<World.Width;x++)
                SetGlyph(x,y,world.Floor[x,y]?'.':'#',world.Floor[x,y]?Color.Gray:Color.DarkGray);
        foreach(var p in world.Parts) SetGlyph(p.X,p.Y,'+',Color.Yellow);
        foreach(var p in world.Rivals) SetGlyph(p.X,p.Y,'C',Color.Red);
        SetGlyph(world.Exit.X,world.Exit.Y,'>',Color.Green);
        SetGlyph(world.Player.X,world.Player.Y,'@',Color.Cyan);
        Print(0,World.Height,"VLADMIRO: RODAS EM CHAMAS");
        Print(0,World.Height+1,$"Fase: {world.Level} | Pontos: {world.Score} | Turnos: {world.Turns}");
        Print(0,World.Height+2,"Setas: mover | + pecas | C rival | > saida");
    }
}
