using Prototype.Lord.Application.Interfaces;

namespace Prototype.Lord.Application.Tests.Handlers.Tenants.Commands;

internal sealed class RecordingDatabaseMigrationService : IDatabaseMigrationService
{
    public List<string> MigratedConnectionStrings { get; } = [];
    public List<string> DroppedConnectionStrings { get; } = [];
    public Exception? MigrateException { get; init; }
    public Exception? DropException { get; init; }

    public Task MigrateDatabaseAsync(string connectionString)
    {
        MigratedConnectionStrings.Add(connectionString);

        if (MigrateException is not null)
        {
            throw MigrateException;
        }

        return Task.CompletedTask;
    }

    public Task DropDatabaseAsync(string connectionString)
    {
        DroppedConnectionStrings.Add(connectionString);

        if (DropException is not null)
        {
            throw DropException;
        }

        return Task.CompletedTask;
    }
}
