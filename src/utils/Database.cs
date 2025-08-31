using Npgsql;

namespace Utils;

public class Database(string? connectionString = null)
{
    private readonly string? _connectionString = connectionString ?? Environment.GetEnvironmentVariable("DB_URL");

    public NpgsqlConnection GetConnection() => new(_connectionString);
}