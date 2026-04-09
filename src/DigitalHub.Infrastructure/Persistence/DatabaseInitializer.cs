using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DigitalHub.Infrastructure.Persistence;

public static class DatabaseInitializer
{
    public static async Task ApplyMigrationsAsync(ApplicationDbContext db, CancellationToken cancellationToken = default)
    {
        var connectionString = db.Database.GetConnectionString();
        if (!string.IsNullOrEmpty(connectionString))
            PostgresDatabaseCreator.EnsureDatabaseExists(connectionString);

        try
        {
            await db.Database.MigrateAsync(cancellationToken);
        }
        catch (Exception ex) when (IsPostgresObjectAlreadyExists(ex))
        {
            throw new InvalidOperationException(
                "EF Core migration failed because tables already exist in PostgreSQL while migrations expect an empty schema. " +
                "This happens when the database volume still holds an older schema (or missing __EFMigrationsHistory) after migration history changed. " +
                "Fix: remove the DB volume and recreate (e.g. `docker compose down -v` then `docker compose up --build`), or drop the database `digitalhub` manually and run again.",
                ex);
        }
    }

    private static bool IsPostgresObjectAlreadyExists(Exception ex)
    {
        for (var e = ex; e is not null; e = e.InnerException)
        {
            if (e is PostgresException pg
                && (pg.SqlState == "42P07" // duplicate_table
                    || pg.Message.Contains("already exists", StringComparison.OrdinalIgnoreCase)))
                return true;
        }

        return false;
    }
}
