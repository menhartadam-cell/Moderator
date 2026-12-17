namespace Moderator;

public class ModerationStats
{
    public int Permitted { get; private set; }
    public int Censored { get; private set; }
    public int Blocked { get; private set; }

    // Totalul este calculat din cele trei contoare.
    public int Total => Permitted + Censored + Blocked;

    // Aceasta metoda se aboneaza la evenimentul MessageModerated.
    public void Register(ModerationResult result)
    {
        switch (result.Verdict)
        {
            case Verdict.Permis:
                Permitted++;
                break;

            case Verdict.Cenzurat:
                Censored++;
                break;

            case Verdict.Blocat:
                Blocked++;
                break;
        }
    }
}
