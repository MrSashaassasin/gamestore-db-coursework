using System;
using System.IO;
using System.Text.Json;
using Npgsql;

namespace GameStoreApp.Data;

public class DatabaseSettings
{
    public string Provider { get; set; } = "Auto";
    public string PostgreSqlConnection { get; set; } = "Host=localhost;Port=5432;Database=gamestore_db;Username=postgres;Password=postgres";
    public string SqliteFile { get; set; } = "gamestore_local.db";
}

public class RootSettings
{
    public DatabaseSettings Database { get; set; } = new();
}

public static class AppConfig
{
    public static DatabaseSettings Current { get; private set; } = new();
    public static bool ActiveIsPostgreSql { get; private set; }
    public static string ActiveProviderDescription => ActiveIsPostgreSql
        ? "PostgreSQL (Npgsql / EF Core)"
        : "Локальная реляционная БД (EF Core / автономный режим PostgreSQL-схемы)";

    private static string ConfigPath => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "appsettings.json");

    public static void Load()
    {
        AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

        try
        {
            if (File.Exists(ConfigPath))
            {
                string json = File.ReadAllText(ConfigPath);
                var root = JsonSerializer.Deserialize<RootSettings>(json, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
                if (root?.Database != null)
                    Current = root.Database;
            }
        }
        catch
        {
            Current = new DatabaseSettings();
        }

        ResolveActiveProvider();
    }

    public static void Save(DatabaseSettings updated)
    {
        Current = updated;
        var root = new RootSettings { Database = updated };
        string json = JsonSerializer.Serialize(root, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(ConfigPath, json);
        ResolveActiveProvider();
    }

    public static void ResolveActiveProvider()
    {
        if (string.Equals(Current.Provider, "Sqlite", StringComparison.OrdinalIgnoreCase))
        {
            ActiveIsPostgreSql = false;
            return;
        }

        if (string.Equals(Current.Provider, "PostgreSQL", StringComparison.OrdinalIgnoreCase))
        {
            ActiveIsPostgreSql = CanConnectPostgreSql(Current.PostgreSqlConnection, out _);
            return;
        }

        // Auto: try PostgreSQL quickly; fall back to local DB if credentials/database aren't configured yet
        ActiveIsPostgreSql = CanConnectPostgreSql(Current.PostgreSqlConnection, out _);
    }

    public static bool CanConnectPostgreSql(string connectionString, out string errorMessage)
    {
        try
        {
            var builder = new NpgsqlConnectionStringBuilder(connectionString)
            {
                Timeout = 2,
                CommandTimeout = 5
            };
            using var conn = new NpgsqlConnection(builder.ConnectionString);
            conn.Open();
            errorMessage = string.Empty;
            return true;
        }
        catch (Exception ex)
        {
            errorMessage = ex.Message;
            return false;
        }
    }

    public static string GetSqliteConnectionString()
    {
        string dbPath = Path.IsPathRooted(Current.SqliteFile)
            ? Current.SqliteFile
            : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Current.SqliteFile);
        return $"Data Source={dbPath}";
    }
}
