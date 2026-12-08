using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Moderator;

public class Moderator
{
    private readonly List<string> keywords = new List<string>
    {
        "prost", "urat", "idiot"
    };

    // Abonatii vor fi anuntati dupa fiecare mesaj moderat.
    public event Action<ModerationResult>? MessageModerated;

    // Intoarcem o copie ordonata, fara a expune lista interna.
    public IReadOnlyList<string> GetKeywords()
    {
        return keywords
            .OrderBy(word => word, StringComparer.CurrentCultureIgnoreCase)
            .ToList()
            .AsReadOnly();
    }

    public bool AddKeyword(string keyword)
    {
        if (string.IsNullOrWhiteSpace(keyword))
        {
            return false;
        }

        keyword = keyword.Trim();

        if (keyword.Length > 64)
        {
            return false;
        }

        // "Test" si "test" sunt considerate acelasi cuvant.
        bool exists = keywords.Any(word =>
            word.Equals(keyword, StringComparison.OrdinalIgnoreCase));

        if (exists)
        {
            return false;
        }

        // Moderate foloseste aceasta lista, deci schimbarea e imediata.
        keywords.Add(keyword);
        return true;
    }

    public bool DeleteKeyword(string keyword)
    {
        if (string.IsNullOrWhiteSpace(keyword))
        {
            return false;
        }

        keyword = keyword.Trim();

        // RemoveAll intoarce numarul elementelor eliminate.
        int removed = keywords.RemoveAll(word =>
            word.Equals(keyword, StringComparison.OrdinalIgnoreCase));

        return removed > 0;
    }

    public ModerationResult Moderate(string text)
    {
        // Pastram fiecare aparitie, inclusiv repetarile.
        List<string> found = new List<string>();
        string censoredText = text;

        foreach (string keyword in keywords)
        {
            string pattern = $@"\b{Regex.Escape(keyword)}\b";

            MatchCollection matches = Regex.Matches(
                text, pattern, RegexOptions.IgnoreCase);

            for (int i = 0; i < matches.Count; i++)
            {
                found.Add(keyword);
            }

            censoredText = Regex.Replace(
                censoredText,
                pattern,
                match => new string('*', match.Length),
                RegexOptions.IgnoreCase);
        }

        Verdict verdict;

        if (found.Count == 0)
        {
            verdict = Verdict.Permis;
        }
        else if (found.Count <= 2)
        {
            verdict = Verdict.Cenzurat;
        }
        else
        {
            verdict = Verdict.Blocat;
        }

        ModerationResult result = new ModerationResult(
            text, verdict, found.AsReadOnly(), censoredText);

        // Anuntam abonatii, daca exista. Moderator nu ii cunoaste.
        MessageModerated?.Invoke(result);

        return result;
    }
}