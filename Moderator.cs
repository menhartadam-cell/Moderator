using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Moderator;

public class Moderator
{
    private readonly List<string> keywords = new List<string>();

    public Moderator(IEnumerable<string>? initialKeywords = null)
    {
        foreach (string keyword in initialKeywords ?? new[] { "prost", "urat", "idiot" })
        {
            AddKeyword(keyword);
        }
    }

    public event Action<ModerationResult>? MessageModerated;

    public IReadOnlyList<string> GetKeywords()
    {
        return keywords
            .OrderBy(word => word, StringComparer.CurrentCultureIgnoreCase)
            .ToList()
            .AsReadOnly();
    }

    public bool AddKeyword(string keyword)
    {
        // Validam si normalizam cuvantul prin clasa comuna.
        if (!InputValidator.TryValidateNewKeyword(
            keyword, keywords, out string normalizedKeyword, out _))
        {
            return false;
        }

        keywords.Add(normalizedKeyword);
        return true;
    }

    public bool DeleteKeyword(string keyword)
    {
        if (!InputValidator.TryValidateKeyword(
            keyword, out string normalizedKeyword, out _))
        {
            return false;
        }

        int removed = keywords.RemoveAll(word =>
            word.Equals(normalizedKeyword, StringComparison.OrdinalIgnoreCase));

        return removed > 0;
    }

    public ModerationResult Moderate(string text)
    {
        // Pastram fiecare aparitie, inclusiv repetarile.
        List<string> found = new List<string>();
        char[] censoredCharacters = text.ToCharArray();

        foreach (string keyword in keywords)
        {
            string pattern = $@"\b{Regex.Escape(keyword)}\b";

            MatchCollection matches = Regex.Matches(
                text, pattern, RegexOptions.IgnoreCase);

            for (int i = 0; i < matches.Count; i++)
            {
                found.Add(keyword);
            }

            // Cautam mereu in original; cenzuram reuniunea tuturor potrivirilor.
            foreach (Match match in matches)
            {
                for (int i = match.Index; i < match.Index + match.Length; i++)
                {
                    censoredCharacters[i] = '*';
                }
            }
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
            text, verdict, found.AsReadOnly(), new string(censoredCharacters));

        // Notificam ascultatorii fara a cunoaste identitatea lor.
        MessageModerated?.Invoke(result);

        return result;
    }
}
