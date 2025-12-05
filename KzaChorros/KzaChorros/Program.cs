using KzaChorros;

public static class Program
{
    [System.STAThread]
    static void Main()
    {
        using var game = new Game1();
        game.Run();
    }
}