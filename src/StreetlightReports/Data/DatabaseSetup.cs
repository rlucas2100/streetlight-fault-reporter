using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace StreetlightReports.Data;

public static class DatabaseSetup
{
    public const string ConnectionStringName = "Streetlights";

    /// <summary>
    /// Reads the SQLite connection string and turns a relative file path into one under the
    /// project folder, so the app and the `dotnet ef` tool always use the same database file.
    /// </summary>
    public static string ResolveSqliteConnectionString(IConfiguration configuration, IHostEnvironment environment)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException(
                $"Add a connection string called '{ConnectionStringName}' to appsettings.json.");

        var builder = new SqliteConnectionStringBuilder(connectionString);
        if (builder.DataSource is not ("" or ":memory:") && !Path.IsPathRooted(builder.DataSource))
        {
            builder.DataSource = Path.Combine(environment.ContentRootPath, builder.DataSource);
        }

        return builder.ToString();
    }

    /// <summary>
    /// Brings the database schema up to date, then adds the demo data.
    /// Laravel equivalent: php artisan migrate --seed.
    /// </summary>
    /// <remarks>
    /// Migrating on startup suits a single-server demo. With several servers (or SQL Server in
    /// production) you would run `dotnet ef migrations script --idempotent` from the deployment
    /// pipeline instead, so two instances never race to migrate the same database.
    /// </remarks>
    public static async Task PrepareDatabaseAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // SQLite creates the database file, but not the folder it lives in.
        var dataSource = new SqliteConnectionStringBuilder(db.Database.GetConnectionString()).DataSource;
        var folder = Path.GetDirectoryName(dataSource);
        if (!string.IsNullOrEmpty(folder))
        {
            Directory.CreateDirectory(folder);
        }

        await db.Database.MigrateAsync();
        await scope.ServiceProvider.GetRequiredService<DemoDataSeeder>().SeedAsync();
    }
}
