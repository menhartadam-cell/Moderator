using System;
using System.Linq;

namespace Moderator;

internal class Program
{
    static void Main(string[] args)
    {
        // Folosim acelasi moderator pentru toate mesajele.
        Moderator moderator = new Moderator();

        // Meniul se repeta pana cand utilizatorul alege 0.
        while (true)
        {
            Console.WriteLine("\n=== MODERATOR DE MESAJE ===");
            Console.WriteLine("1. Modereaza un mesaj");
            Console.WriteLine("2. Cuvinte-cheie");
            Console.WriteLine("3. Moderare in lot");
            Console.WriteLine("4. Statistici");
            Console.WriteLine("0. Iesire");
            Console.Write("Alege optiunea: ");

            string? input = Console.ReadLine();

            // ReadLine poate intoarce null daca intrarea este inchisa.
            if (input is null)
            {
                return;
            }

            // TryParse evita o exceptie daca se introduc litere.
            if (!int.TryParse(input, out int option))
            {
                Console.WriteLine("Introdu un numar din meniu.");
                continue;
            }

            switch (option)
            {
                case 1:
                    ModerateMessage(moderator);
                    break;

                // Le implementam in etapele urmatoare.
                case 2:
                case 3:
                case 4:
                    Console.WriteLine(
                        "Optiunea va fi disponibila intr-o etapa urmatoare.");
                    break;

                case 0:
                    Console.WriteLine("La revedere!");
                    return;

                default:
                    Console.WriteLine(
                        "Alege una dintre optiunile 0, 1, 2, 3 sau 4.");
                    break;
            }
        }
    }

    static void ModerateMessage(Moderator moderator)
    {
        Console.Write("Scrie mesajul: ");
        string? text = Console.ReadLine();

        if (string.IsNullOrWhiteSpace(text))
        {
            Console.WriteLine("Mesajul nu poate fi gol.");
            return;
        }

        // Moderator calculeaza rezultatul, iar Program il afiseaza.
        ModerationResult result = moderator.Moderate(text);
        ShowResult(result);
    }

    static void ShowResult(ModerationResult result)
    {
        Console.WriteLine($"\nVerdict: {result.Verdict}");
        Console.WriteLine($"Aparitii totale: {result.Found.Count}");

        if (result.Found.Count == 0)
        {
            Console.WriteLine("Cuvinte gasite: niciunul.");
        }
        else
        {
            Console.WriteLine("Cuvinte gasite:");

            // Grupam aparitiile aceluiasi cuvant pentru a le numara.
            foreach (var group in result.Found.GroupBy(
                word => word, StringComparer.OrdinalIgnoreCase))
            {
                Console.WriteLine(
                    $"- {group.Key}: {group.Count()} aparitii");
            }
        }

        Console.WriteLine($"Text cenzurat: {result.CensoredText}");
    }
}