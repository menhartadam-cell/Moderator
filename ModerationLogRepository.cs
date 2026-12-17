using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;

namespace Moderator;

public sealed class ModerationLogRepository
{
    private readonly KeywordRepository database = KeywordRepository.Instance;

    // Fiecare metoda urmeaza exemplul BookRepository din C3, pagina 48.
    public async Task InitializeAsync()
    {
        using var connection = new SqliteConnection(database.ConnectionString);
        await connection.OpenAsync();

        using var command = connection.CreateCommand();
        command.CommandText = @"
            CREATE TABLE IF NOT EXISTS Moderations (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                CreatedAt TEXT NOT NULL,
                Text TEXT NOT NULL,
                Verdict TEXT NOT NULL
            );";
        await command.ExecuteNonQueryAsync();
    }

    public async Task LogAsync(ModerationResult result)
    {
        using var connection = new SqliteConnection(database.ConnectionString);
        await connection.OpenAsync();

        using var command = connection.CreateCommand();
        command.CommandText = @"
            INSERT INTO Moderations (CreatedAt, Text, Verdict)
            VALUES ($createdAt, $text, $verdict);";

        // Parametri SQL, ca in C3, pagina 44.
        command.Parameters.AddWithValue("$createdAt",
            DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$text", result.Text);
        command.Parameters.AddWithValue("$verdict", result.Verdict.ToString());
        await command.ExecuteNonQueryAsync();
    }

    public async Task<List<ModerationLogEntry>> GetRecentAsync(int count)
    {
        if (count < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(count),
                "Numarul de mesaje trebuie sa fie pozitiv.");
        }

        using var connection = new SqliteConnection(database.ConnectionString);
        await connection.OpenAsync();

        using var command = connection.CreateCommand();
        command.CommandText = @"
            SELECT CreatedAt, Text, Verdict
            FROM Moderations
            ORDER BY Id DESC
            LIMIT $count;";
        command.Parameters.AddWithValue("$count", count);

        using var reader = await command.ExecuteReaderAsync();
        var entries = new List<ModerationLogEntry>();
        while (await reader.ReadAsync())
        {
            DateTime createdAt = DateTime.Parse(reader.GetString(0),
                CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
            string text = reader.GetString(1);
            Verdict verdict = Enum.Parse<Verdict>(reader.GetString(2));
            entries.Add(new ModerationLogEntry(createdAt, text, verdict));
        }
        return entries;
    }
}
