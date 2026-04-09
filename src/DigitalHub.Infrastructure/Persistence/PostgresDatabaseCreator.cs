using Npgsql;

namespace DigitalHub.Infrastructure.Persistence;

public static class PostgresDatabaseCreator
{
    public static void EnsureDatabaseExists(string connectionString)
    {
        var builder = new NpgsqlConnectionStringBuilder(connectionString);
        var database = builder.Database;
        if (string.IsNullOrWhiteSpace(database))
            return;

        builder.Database = "postgres";
        using var connection = new NpgsqlConnection(builder.ConnectionString);
        connection.Open();

        using (var check = connection.CreateCommand())
        {
            check.CommandText = "SELECT 1 FROM pg_database WHERE datname = @name";
            check.Parameters.AddWithValue("name", database);
            if (check.ExecuteScalar() is not null)
                return;
        }

        using var create = connection.CreateCommand();
        var escaped = database.Replace("\"", "");
        create.CommandText = $"""CREATE DATABASE "{escaped}" """;
        create.ExecuteNonQuery();
    }
}
