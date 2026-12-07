using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Moderator;

public class Moderator
{
    // Pentru inceput, cuvintele interzise sunt scrise direct in cod.
    private readonly List<string> keywords = new List<string>
    {
        "prost", "urat", "idiot"
    };

    public ModerationResult Moderate(string text)
    {
        // Pastram fiecare aparitie, inclusiv repetarile.
        List<string> found = new List<string>();
        string censoredText = text;

        foreach (string keyword in keywords)
        {
            // Cautam cuvantul intreg.
            // De exemplu, "prost" nu trebuie gasit in "prostie".
            string pattern = $@"\b{Regex.Escape(keyword)}\b";

            // Cautam in textul original, ignorand literele mari/mici.
            MatchCollection matches = Regex.Matches(
                text, pattern, RegexOptions.IgnoreCase);

            // Daca un cuvant apare de trei ori, il adaugam de trei ori.
            for (int i = 0; i < matches.Count; i++)
            {
                found.Add(keyword);
            }

            // Inlocuim fiecare aparitie cu acelasi numar de stele.
            censoredText = Regex.Replace(
                censoredText,
                pattern,
                match => new string('*', match.Length),
                RegexOptions.IgnoreCase);
        }

        // Stabilim verdictul dupa numarul total de aparitii.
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

        // Returnam rezultatul; afisarea o vom face in Program.cs.
        return new ModerationResult(
            text, verdict, found.AsReadOnly(), censoredText);
    }
}