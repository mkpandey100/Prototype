using Microsoft.EntityFrameworkCore;
using Prototype.Lord.Application.Handlers.Tenants.Commands.CreateTenant;
using Prototype.Lord.Domain.Enums;
using Prototype.Lord.Infrastructure.Persistance.Context;

namespace Prototype.Lord.Application.Tests.Handlers.Tenants.Commands;

public class CreateTenantCommandHandlerTests
{
    [Fact]
    public async Task Handle_CreatesTenantAndMigratesTenantDatabase()
    {
        await using var context = CreateContext();
        var migrationService = new RecordingDatabaseMigrationService();
        var handler = new CreateTenantCommandHandler(migrationService, context);

        var result = await handler.Handle(new CreateTenantCommand { Name = "Acme" }, CancellationToken.None);

        var tenant = await context.Tenants.SingleAsync();
        Assert.Equal(Status.Success, result.Status);
        Assert.Equal("Successfully created Tenant Acme.", result.Message);
        Assert.Equal("Acme", tenant.Name);
        Assert.Equal("Server=.;Database=Prototype.Acme;Trusted_Connection=True;MultipleActiveResultSets=true;Encrypt=True;TrustServerCertificate=True;", tenant.DbConnection);
        Assert.Equal([tenant.DbConnection], migrationService.MigratedConnectionStrings);
        Assert.Empty(migrationService.DroppedConnectionStrings);
    }

    [Fact]
    public async Task Handle_WhenMigrationFails_ThrowsExceptionWithMigrationMessage()
    {
        await using var context = CreateContext();
        var migrationService = new RecordingDatabaseMigrationService
        {
            MigrateException = new InvalidOperationException("migration failed")
        };
        var handler = new CreateTenantCommandHandler(migrationService, context);

        var exception = await Assert.ThrowsAsync<Exception>(() =>
            handler.Handle(new CreateTenantCommand { Name = "Broken" }, CancellationToken.None));

        Assert.Equal("migration failed", exception.Message);
        Assert.Equal(["Server=.;Database=Prototype.Broken;Trusted_Connection=True;MultipleActiveResultSets=true;Encrypt=True;TrustServerCertificate=True;"], migrationService.MigratedConnectionStrings);
    }

    private static AdminPortalDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AdminPortalDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new AdminPortalDbContext(options);
    }
}
