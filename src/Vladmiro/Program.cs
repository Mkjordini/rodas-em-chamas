using Vladmiro;

namespace Vladmiro;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        using var game = new ArcadeGame();
        game.Run();
    }
}