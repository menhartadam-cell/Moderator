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
                    Console.WriteLine(
                        "Moderarea in lot se implementeaza la Etapa 4.");
                    break;

                case 4:
                    ShowStats(stats);
                    break;
            }
        }
    }

    // Citeste o optiune valida. null inseamna sfarsitul intrarii.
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

            if (int.TryParse(input, out int option)
                && option >= 0
                && option <= maximum)
            {
                return option;
            }

            Console.WriteLine(
                $"Introdu un numar intre 0 si {maximum}.");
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

            if (string.IsNullOrWhiteSpace(text))
            {
                Console.WriteLine("Mesajul nu poate fi gol.");
                continue;
            }

            if (text.Length > 500)
            {
                Console.WriteLine(
                    "Mesajul poate avea cel mult 500 de caractere.");
                continue;
            }

            // Evenimentul declanseaza afisarea si numararea.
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

    // Citeste un cuvant, elimina spatiile de la capete si il valideaza.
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

            string keyword = input.Trim();

            if (keyword.Length == 0)
            {
                Console.WriteLine("Cuvantul nu poate fi gol.");
                continue;
            }

            if (keyword.Length > 64)
            {
                Console.WriteLine(
                    "Cuvantul poate avea cel mult 64 de caractere.");
                continue;
            }

            return keyword;
        }
    }

    static void AddKeyword(Moderator moderator)
    {
        while (true)
        {
            string? keyword = ReadKeyword("Cuvant nou: ");

            if (keyword is null)
            {
                return;
            }

            if (moderator.AddKeyword(keyword))
            {
                Console.WriteLine(
                    $"Cuvantul \"{keyword}\" a fost adaugat.");
                return;
            }

            Console.WriteLine(
                "Cuvantul exista deja. Introdu alt cuvant.");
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

    // Afiseaza rezultatul colorat, ca abonat la eveniment.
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
            // Revenim la culoarea initiala.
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