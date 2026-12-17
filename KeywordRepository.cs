using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;

namespace Moderator;

public sealed class KeywordRepository
{
    // Singleton cu Lazy<T>, ca in C2, pagina 41.
    private static readonly Lazy<KeywordRepository> instance =
        new Lazy<KeywordRepository>(() => new KeywordRepository());

    public static KeywordRepository Instance => instance.Value;

    private string? connectionString;
    public string DatabasePath { get; private set; } = string.Empty;

    // Jurnalul foloseste aceeasi configurare, dar isi deschide propria conexiune.
    internal string ConnectionString => connectionString
        ?? throw new InvalidOperationException("Configureaza mai intai baza de date.");

    private KeywordRepository()
    {
    }

    // Apelata la pornire. Calea bazei poate fi configurata o singura data.
    public void Configure(string databasePath)
    {
        if (string.IsNullOrWhiteSpace(databasePath))
        {
            throw new ArgumentException("Calea bazei de date nu poate fi goala.",
                nameof(databasePath));
        }

        string fullPath = Path.GetFullPath(databasePath);
        if (connectionString is not null)
        {
            if (DatabasePath != fullPath)
            {
                throw new InvalidOperationException(
                    "Calea bazei de date a fost deja configurata.");
            }
            return;
        }

        DatabasePath = fullPath;
        connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = DatabasePath
        }.ToString();
    }

    public async Task InitializeAsync()
    {
        // Modelul din C3, paginile 43-48, si C4, pagina 11:
        // conexiune -> OpenAsync -> comanda -> await -> eliberare prin using.
        using var connection = new SqliteConnection(ConnectionString);
        await connection.OpenAsync();

        using var command = connection.CreateCommand();
        command.CommandText = @"
            CREATE TABLE IF NOT EXISTS Keywords (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Keyword TEXT NOT NULL UNIQUE COLLATE NOCASE
            );";
        await command.ExecuteNonQueryAsync();
    }

    public async Task<List<string>> GetAllAsync()
    {
        using var connection = new SqliteConnection(ConnectionString);
        await connection.OpenAsync();

        using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT Keyword FROM Keywords ORDER BY Keyword COLLATE NOCASE;";

        using var reader = await command.ExecuteReaderAsync();
        var keywords = new List<string>();
        while (await reader.ReadAsync())
        {
            keywords.Add(reader.GetString(0));
        }
        return keywords;
    }

    public async Task<bool> AddAsync(string keyword)
    {
        if (!InputValidator.TryValidateKeyword(
            keyword, out string normalizedKeyword, out _))
        {
            return false;
        }

        // Verificare in .NET pentru duplicate, inclusiv ȘOC / șoc.
        // Interfata consolei asteapta fiecare operatie inainte de urmatoarea.
        var existingKeywords = await GetAllAsync();
        if (existingKeywords.Contains(normalizedKeyword, StringComparer.OrdinalIgnoreCase))
        {
            return false;
        }

        using var connection = new SqliteConnection(ConnectionString);
        await connection.OpenAsync();

        using var command = connection.CreateCommand();
        command.CommandText = "INSERT INTO Keywords (Keyword) VALUES ($keyword);";
        command.Parameters.AddWithValue("$keyword", normalizedKeyword);
        try
        {
            return await command.ExecuteNonQueryAsync() > 0;
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
        {
            // Constrangerea UNIQUE, tratata ca in C3, pagina 36.
            return false;
        }
    }

    public async Task<bool> DeleteAsync(string keyword)
    {
        if (!InputValidator.TryValidateKeyword(
            keyword, out string normalizedKeyword, out _))
        {
            return false;
        }

        // Gasim forma salvata pentru a putea sterge si cu alte majuscule/diacritice.
        var existingKeywords = await GetAllAsync();
        string? storedKeyword = existingKeywords.FirstOrDefault(word =>
            string.Equals(word, normalizedKeyword, StringComparison.OrdinalIgnoreCase));
        if (storedKeyword is null)
        {
            return false;
        }

        using var connection = new SqliteConnection(ConnectionString);
        await connection.OpenAsync();

        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM Keywords WHERE Keyword = $keyword;";
        command.Parameters.AddWithValue("$keyword", storedKeyword);
        return await command.ExecuteNonQueryAsync() > 0;
    }
}
