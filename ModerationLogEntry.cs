using System;

namespace Moderator;

public record ModerationLogEntry(
    DateTime CreatedAt,
    string Text,
    Verdict Verdict);
