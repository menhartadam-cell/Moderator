namespace Moderator;
class Program
{
    static void Main(string[] args)
    {
        var moderator = new Moderator();
        Console.WriteLine(moderator.Moderate("Salut, ce faci?"));
        Console.WriteLine(moderator.Moderate("Esti PROST si urat"));
        Console.WriteLine(moderator.Moderate("prost prost prost"));
    }
}