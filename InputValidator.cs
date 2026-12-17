using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Moderator;

public static class InputValidator
{
    public const int MaxMessageLength = 500;
    public const int MaxKeywordLength = 64;

    // Verifica numarul introdus in unul dintre meniuri.
    public static bool TryValidateMenuOption(
        string? input, int maximum, out int option, out string error)
    {
        option = 0;

        if (!int.TryParse(input, out int parsed)
            || parsed < 0 || parsed > maximum)
        {
            error = $"Introdu un numar intre 0 si {maximum}.";
            return false;
        }

        option = parsed;
        error = string.Empty;
        return true;
    }

    // Textul original ramane neschimbat pentru jurnalul din Etapa 4.
    public static bool TryValidateMessage(string? text, out string error)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            error = "Mesajul nu poate fi gol.";
            return false;
        }

        if (text.Length > MaxMessageLength)
        {
            error =
                $"Mesajul poate avea cel mult {MaxMessageLength} de caractere.";
            return false;
        }

        error = string.Empty;
        return true;
    }

    // Verifica un cuvant si elimina spatiile de la capete.
    public static bool TryValidateKeyword(
        string? input, out string keyword, out string error)
    {
        keyword = input?.Trim() ?? string.Empty;

        if (keyword.Length == 0)
        {
            error = "Cuvantul nu poate fi gol.";
            return false;
        }

        if (keyword.Length > MaxKeywordLength)
        {
            error =
                $"Cuvantul poate avea cel mult {MaxKeywordLength} de caractere.";
            return false;
        }

        error = string.Empty;
        return true;
    }

    // La adaugare verificam si duplicatele.
    public static bool TryValidateNewKeyword(
        string? input,
        IEnumerable<string> existingKeywords,
        out string keyword,
        out string error)
    {
        if (!TryValidateKeyword(input, out keyword, out error))
        {
            return false;
        }

        // Copia locala poate fi folosita in expresia lambda.
        string normalizedKeyword = keyword;

        bool exists = existingKeywords.Any(existing =>
            string.Equals(
                existing,
                normalizedKeyword,
                StringComparison.OrdinalIgnoreCase));

        if (exists)
        {
            error = "Cuvantul exista deja in lista.";
            return false;
        }

        error = string.Empty;
        return true;
    }

    // Pregateste verificarea fisierului pentru moderarea in lot.
    public static bool TryValidateFilePath(
        string? input, out string path, out string error)
    {
        path = input?.Trim() ?? string.Empty;

        if (path.Length == 0)
        {
            error = "Calea fisierului nu poate fi goala.";
            return false;
        }

        if (!File.Exists(path))
        {
            error = "Fisierul nu exista. Verifica numele si calea lui.";
            return false;
        }

        error = string.Empty;
        return true;
    }
}
