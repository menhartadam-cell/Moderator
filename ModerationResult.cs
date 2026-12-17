namespace Moderator;
public record ModerationResult(
    string Text,
    Verdict Verdict,
    IReadOnlyList<string> Found, // cuvintele gasite
    string CensoredText);
