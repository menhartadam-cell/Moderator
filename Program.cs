using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Diagnostics;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;

namespace Moderator;

internal class Program
{
    static async Task Main(string[] args)
    {
        KeywordRepository keywords = KeywordRepository.Instance;
        ModerationLogRepository log = new ModerationLogRepository();
        try
        {
            string databasePath = Path.Combine(AppContext.BaseDirectory, "moderator.db");
            bool firstRun = !File.Exists(databasePath);
            keywords.Configure(databasePath);
            await keywords.InitializeAsync();
            await log.InitializeAsync();
            if (firstRun)
            {
                foreach (string keyword in new[] { "prost", "urat", "idiot" })
                    await keywords.AddAsync(keyword);
            }
        }
        catch (Exception ex) when (ex is SqliteException or IOException or UnauthorizedAccessException)
        {
            Console.WriteLine($"Nu pot initializa baza de date: {ex.Message}");
            return;
        }

        List<string> savedKeywords;
        try { savedKeywords = await keywords.GetAllAsync(); }
        catch (SqliteException ex)
        {
            Console.WriteLine($"Nu pot incarca lista: {ex.Message}");
            return;
        }
        Moderator moderator = new Moderator(savedKeywords);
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
            Console.WriteLine("5. Jurnal recent");
            Console.WriteLine("6. Export jurnal CSV (bonus)");
            Console.WriteLine("0. Iesire");

            int? option = ReadOption(6);

            if (option is null || option == 0)
            {
                Console.WriteLine("La revedere!");
                return;
            }

            try
            {
                switch (option.Value)
                {
                    case 1:
                        await ModerateMessageAsync(moderator, log);
                        break;

                    case 2:
                        await ManageKeywordsAsync(moderator, keywords);
                        break;

                    case 3:
                        await ModerateBatchAsync(moderator, log);
                        break;

                    case 4:
                        ShowStats(stats);
                        break;
                    case 5:
                        await ShowRecentAsync(log);
                        break;
                    case 6:
                        await ExportCsvAsync(log);
                        break;
                }
            }
            catch (Exception ex) when (ex is SqliteException or IOException or UnauthorizedAccessException)
            {
                Console.WriteLine($"Operatia nu a putut fi terminata: {ex.Message}");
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

    static async Task ModerateMessageAsync(Moderator moderator, ModerationLogRepository log)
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
            ModerationResult result = moderator.Moderate(text);
            await log.LogAsync(result);
            return;
        }
    }

    static async Task ManageKeywordsAsync(Moderator moderator, KeywordRepository repository)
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
                    await AddKeywordAsync(moderator, repository);
                    break;

                case 3:
                    await DeleteKeywordAsync(moderator, repository);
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

    static async Task AddKeywordAsync(Moderator moderator, KeywordRepository repository)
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

            if (await repository.AddAsync(keyword))
            {
                moderator.AddKeyword(keyword);
                Console.WriteLine(
                    $"Cuvantul \"{keyword}\" a fost adaugat.");
                return;
            }

            Console.WriteLine(
                "Cuvantul nu a putut fi adaugat. Incearca din nou.");
        }
    }

    static async Task DeleteKeywordAsync(Moderator moderator, KeywordRepository repository)
    {
        if (moderator.GetKeywords().Count == 0)
        {
            Console.WriteLine("Lista este goala.");
            return;
        }
        ShowKeywords(moderator);
        while (true)
        {
            string? keyword = ReadKeyword("Cuvant de sters: ");
            if (keyword is null) return;
            if (!moderator.GetKeywords().Contains(keyword, StringComparer.OrdinalIgnoreCase))
            {
                Console.WriteLine("Cuvantul nu exista in lista. Incearca din nou.");
                continue;
            }
            if (!ConfirmDeletion(keyword))
            {
                Console.WriteLine("Stergerea a fost anulata.");
                return;
            }
            if (await repository.DeleteAsync(keyword))
            {
                moderator.DeleteKeyword(keyword);
                Console.WriteLine($"Cuvantul \"{keyword}\" a fost sters.");
            }
            return;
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

    static async Task ModerateBatchAsync(Moderator moderator, ModerationLogRepository log)
    {
        while (true)
        {
            Console.Write("Calea fisierului (0 = inapoi): ");
            string? input = Console.ReadLine();
            if (input is null || input.Trim() == "0") return;
            if (!InputValidator.TryValidateFilePath(input, out string path, out string error))
            {
                Console.WriteLine(error);
                continue;
            }
            var batchStats = new ModerationStats();
            int invalid = 0;
            int lineNumber = 0;
            var timer = Stopwatch.StartNew();
            bool complete = false;
            try
            {
                await foreach (string line in File.ReadLinesAsync(path))
                {
                    lineNumber++;
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    if (!InputValidator.TryValidateMessage(line, out error))
                    {
                        invalid++;
                        Console.WriteLine($"Linia {lineNumber} ignorata: {error}");
                        continue;
                    }
                    ModerationResult result = moderator.Moderate(line);
                    batchStats.Register(result);
                    await log.LogAsync(result);
                }
                complete = true;
            }
            finally
            {
                timer.Stop();
                Console.WriteLine(complete ? "\n=== RAPORT LOT ===" : "\n=== RAPORT PARTIAL - LOT INTRERUPT ===");
                Console.WriteLine($"Total moderat: {batchStats.Total}");
                Console.WriteLine($"Permise: {batchStats.Permitted}; Cenzurate: {batchStats.Censored}; Blocate: {batchStats.Blocked}");
                Console.WriteLine($"Linii invalide: {invalid}; Durata: {timer.Elapsed.TotalMilliseconds:F2} ms");
            }
            return;
        }
    }

    static async Task ShowRecentAsync(ModerationLogRepository log)
    {
        var entries = await log.GetRecentAsync(20);
        if (entries.Count == 0) Console.WriteLine("Jurnalul este gol.");
        foreach (var entry in entries)
            Console.WriteLine($"{entry.CreatedAt.ToLocalTime():yyyy-MM-dd HH:mm:ss} | {entry.Verdict} | {entry.Text}");
    }

    static async Task ExportCsvAsync(ModerationLogRepository log)
    {
        Console.Write("Fisier CSV (Enter = jurnal.csv, 0 = inapoi): ");
        string? input = Console.ReadLine();
        if (input is null || input.Trim() == "0") return;
        string path = string.IsNullOrWhiteSpace(input) ? "jurnal.csv" : input.Trim();
        try
        {
            path = Path.GetFullPath(path);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            Console.WriteLine($"Cale invalida: {ex.Message}");
            return;
        }
        if (File.Exists(path))
        {
            Console.Write("Fisierul exista. Suprascrii? (da/nu): ");
            if (!string.Equals(Console.ReadLine()?.Trim(), "da", StringComparison.OrdinalIgnoreCase)) return;
        }
        var entries = await log.GetRecentAsync(int.MaxValue);
        using var writer = new StreamWriter(path, false, new System.Text.UTF8Encoding(true));
        await writer.WriteLineAsync("CreatedAt,Text,Verdict");
        foreach (var entry in entries)
        {
            string date = Csv(entry.CreatedAt.ToString("O"));
            string text = Csv(entry.Text);
            string verdict = Csv(entry.Verdict.ToString());
            await writer.WriteLineAsync($"{date},{text},{verdict}");
        }
        await writer.FlushAsync();
        Console.WriteLine($"Exportate {entries.Count} mesaje in {path}");
    }

    static string Csv(string value) => "\"" + value.Replace("\"", "\"\"") + "\"";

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
