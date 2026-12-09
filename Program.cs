using System;
using System.Collections.Generic;
using System.Linq;

namespace Moderator;

internal class Program
{
    static void Main(string[] args)
    {
        Moderator moderator = new Moderator();
        ModerationStats stats = new ModerationStats();

        // Doi abonati independenti: statisticile si afisarea.
        moderator.MessageModerated += stats.Register;
        moderator.MessageModerated += ShowResult;

        while (true)
        {
            Console.WriteLine("\n=== MODERATOR DE MESAJE ===");
            Console.WriteLine("1. Modereaza un mesaj");
            Console.WriteLine("2. Cuvinte-cheie");
            Console.WriteLine("3. Moderare in lot");
            Console.WriteLine("4. Statistici");
            Console.WriteLine("0. Iesire");

            int? option = ReadOption(4);

            if (option is null || option == 0)
            {
                Console.WriteLine("La revedere!");
                return;
            }

            switch (option.Value)
            {
                case 1:
                    ModerateMessage(moderator);
                    break;

                case 2:
                    ManageKeywords(moderator);
                    break;

                case 3:
                    ValidateBatchFile();
                    break;

                case 4:
                    ShowStats(stats);
                    break;
            }
        }
    }

    static int? ReadOption(int maximum)
    {
        while (true)
        {
            Console.Write("Alege optiunea: ");
            string? input = Console.ReadLine();

            if (input is null)
            {
                return null;
            }

            if (InputValidator.TryValidateMenuOption(
                input, maximum, out int option, out string error))
            {
                return option;
            }

            Console.WriteLine(error);
        }
    }

    static void ModerateMessage(Moderator moderator)
    {
        while (true)
        {
            Console.Write("Scrie mesajul: ");
            string? text = Console.ReadLine();

            if (text is null)
            {
                return;
            }

            if (!InputValidator.TryValidateMessage(
                text, out string error))
            {
                Console.WriteLine(error);
                continue;
            }

            // Evenimentul actualizeaza statisticile si afiseaza rezultatul.
            moderator.Moderate(text);
            return;
        }
    }

    static void ManageKeywords(Moderator moderator)
    {
        while (true)
        {
            Console.WriteLine("\n=== CUVINTE-CHEIE ===");
            Console.WriteLine("1. Afisare alfabetica");
            Console.WriteLine("2. Adaugare");
            Console.WriteLine("3. Stergere");
            Console.WriteLine("0. Inapoi");

            int? option = ReadOption(3);

            if (option is null || option == 0)
            {
                return;
            }

            switch (option.Value)
            {
                case 1:
                    ShowKeywords(moderator);
                    break;

                case 2:
                    AddKeyword(moderator);
                    break;

                case 3:
                    DeleteKeyword(moderator);
                    break;
            }
        }
    }

    static void ShowKeywords(Moderator moderator)
    {
        IReadOnlyList<string> keywords = moderator.GetKeywords();

        if (keywords.Count == 0)
        {
            Console.WriteLine("Lista de cuvinte-cheie este goala.");
            return;
        }

        Console.WriteLine(
            "Cuvinte interzise, in ordine alfabetica:");

        foreach (string keyword in keywords)
        {
            Console.WriteLine($"- {keyword}");
        }
    }

    static string? ReadKeyword(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string? input = Console.ReadLine();

            if (input is null)
            {
                return null;
            }

            if (InputValidator.TryValidateKeyword(
                input, out string keyword, out string error))
            {
                return keyword;
            }

            Console.WriteLine(error);
        }
    }

    static void AddKeyword(Moderator moderator)
    {
        while (true)
        {
            Console.Write("Cuvant nou: ");
            string? input = Console.ReadLine();

            if (input is null)
            {
                return;
            }

            if (!InputValidator.TryValidateNewKeyword(
                input,
                moderator.GetKeywords(),
                out string keyword,
                out string error))
            {
                Console.WriteLine(error);
                continue;
            }

            if (moderator.AddKeyword(keyword))
            {
                Console.WriteLine(
                    $"Cuvantul \"{keyword}\" a fost adaugat.");
                return;
            }

            Console.WriteLine(
                "Cuvantul nu a putut fi adaugat. Incearca din nou.");
        }
    }

    static void DeleteKeyword(Moderator moderator)
    {
        if (moderator.GetKeywords().Count == 0)
        {
            Console.WriteLine(
                "Lista este goala. Nu exista cuvinte de sters.");
            return;
        }

        ShowKeywords(moderator);

        string? keyword = ReadKeyword("Cuvant de sters: ");

        if (keyword is null)
        {
            return;
        }

        if (!moderator.GetKeywords().Contains(
            keyword, StringComparer.OrdinalIgnoreCase))
        {
            Console.WriteLine("Cuvantul nu exista in lista.");
            return;
        }

        if (!ConfirmDeletion(keyword))
        {
            Console.WriteLine("Stergerea a fost anulata.");
            return;
        }

        if (moderator.DeleteKeyword(keyword))
        {
            Console.WriteLine(
                $"Cuvantul \"{keyword}\" a fost sters.");
        }
    }

    static bool ConfirmDeletion(string keyword)
    {
        while (true)
        {
            Console.Write(
                $"Confirmi stergerea cuvantului \"{keyword}\"? (da/nu): ");

            string? answer = Console.ReadLine()?
                .Trim()
                .ToLowerInvariant();

            if (answer is null || answer == "nu" || answer == "n")
            {
                return false;
            }

            if (answer == "da" || answer == "d")
            {
                return true;
            }

            Console.WriteLine("Raspunde cu da sau nu.");
        }
    }

    // In Etapa 3 verificam calea.
    // Citirea mesajelor se adauga in Etapa 4.
    static void ValidateBatchFile()
    {
        while (true)
        {
            Console.Write("Calea fisierului (0 = inapoi): ");
            string? input = Console.ReadLine();

            if (input is null || input.Trim() == "0")
            {
                return;
            }

            if (!InputValidator.TryValidateFilePath(
                input, out string path, out string error))
            {
                Console.WriteLine(error);
                continue;
            }

            Console.WriteLine($"Fisier valid: {path}");
            Console.WriteLine(
                "Citirea si moderarea in lot urmeaza la Etapa 4.");
            return;
        }
    }

    static void ShowResult(ModerationResult result)
    {
        bool useColor = !Console.IsOutputRedirected;

        ConsoleColor previousColor = useColor
            ? Console.ForegroundColor
            : ConsoleColor.Gray;

        try
        {
            if (useColor)
            {
                Console.ForegroundColor = result.Verdict switch
                {
                    Verdict.Permis => ConsoleColor.Green,
                    Verdict.Cenzurat => ConsoleColor.Yellow,
                    Verdict.Blocat => ConsoleColor.Red,
                    _ => previousColor
                };
            }

            Console.WriteLine($"\nVerdict: {result.Verdict}");
            Console.WriteLine(
                $"Aparitii totale: {result.Found.Count}");

            if (result.Found.Count == 0)
            {
                Console.WriteLine("Cuvinte gasite: niciunul.");
            }
            else
            {
                Console.WriteLine("Cuvinte gasite:");

                foreach (var group in result.Found.GroupBy(
                    word => word, StringComparer.OrdinalIgnoreCase))
                {
                    Console.WriteLine(
                        $"- {group.Key}: {group.Count()} aparitii");
                }
            }

            Console.WriteLine(
                $"Text cenzurat: {result.CensoredText}");
        }
        finally
        {
            if (useColor)
            {
                Console.ForegroundColor = previousColor;
            }
        }
    }

    static void ShowStats(ModerationStats stats)
    {
        Console.WriteLine(
            "\n=== STATISTICI - SESIUNEA CURENTA ===");

        Console.WriteLine($"Mesaje moderate: {stats.Total}");
        Console.WriteLine($"Permise: {stats.Permitted}");
        Console.WriteLine($"Cenzurate: {stats.Censored}");
        Console.WriteLine($"Blocate: {stats.Blocked}");
    }
}