using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace LittleLeaf.Infrastructure.Persistence;

public sealed class DatabaseInitializer
{
    private readonly string _connectionString;
    private readonly ILogger<DatabaseInitializer> _logger;

    public DatabaseInitializer(IConfiguration configuration, ILogger<DatabaseInitializer> logger)
    {
        _connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Connection string 'Default' is missing.");
        _logger = logger;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        var scriptPath = Path.Combine(AppContext.BaseDirectory, "Persistence", "Scripts", "001_schema.sql");
        if (!File.Exists(scriptPath))
        {
            // Fallback for development when content files are relative to project
            var alt = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "LittleLeaf.Infrastructure", "Persistence", "Scripts", "001_schema.sql"));
            scriptPath = File.Exists(alt) ? alt : scriptPath;
        }

        if (!File.Exists(scriptPath))
        {
            _logger.LogWarning("Schema script not found at {Path}. Skipping database initialization.", scriptPath);
            return;
        }

        var sql = await File.ReadAllTextAsync(scriptPath, cancellationToken);
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync(cancellationToken);
        _logger.LogInformation("Database schema ensured from {Path}", scriptPath);
    }
}
