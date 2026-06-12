using Microsoft.EntityFrameworkCore;
using Prototype.Lord.Application.Handlers.Tenants.Commands.DeleteTenant;
using Prototype.Lord.Domain.AdminPortalModels.Tenants;
using Prototype.Lord.Domain.Enums;
using Prototype.Lord.Infrastructure.Persistance.Context;

namespace Prototype.Lord.Application.Tests.Handlers.Tenants.Commands;

public class DeleteTenantCommandHandlerTests
{
    [Fact]
    public async Task Handle_RemovesTenantAndDropsTenantDatabase()
    {
        await using var context = CreateContext();
        var tenant = new Tenant
        {
            Id = 7,
            Name = "Acme",
            DbConnection = "Server=.;Database=Prototype.Acme;Trusted_Connection=True;"
        };
        context.Tenants.Add(tenant);
        await context.SaveChangesAsync(CancellationToken.None);
        var migrationService = new RecordingDatabaseMigrationService();
        var handler = new DeleteTenantCommandHandler(migrationService, context);

        var result = await handler.Handle(new DeleteTenantCommand { Id = tenant.Id }, CancellationToken.None);

        Assert.Equal(Status.Success, result.Status);
        Assert.Equal("Successfully deleted Tenant Acme.", result.Message);
        Assert.Empty(await context.Tenants.ToListAsync());
        Assert.Equal([tenant.DbConnection], migrationService.DroppedConnectionStrings);
        Assert.Empty(migrationService.MigratedConnectionStrings);
    }

    [Fact]
    public async Task Handle_WhenTenantDoesNotExist_ThrowsException()
    {
        await using var context = CreateContext();
        var migrationService = new RecordingDatabaseMigrationService();
        var handler = new DeleteTenantCommandHandler(migrationService, context);

        await Assert.ThrowsAsync<Exception>(() =>
            handler.Handle(new DeleteTenantCommand { Id = 404 }, CancellationToken.None));

        Assert.Empty(migrationService.DroppedConnectionStrings);
        Assert.Empty(migrationService.MigratedConnectionStrings);
    }

    private static AdminPortalDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AdminPortalDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new AdminPortalDbContext(options);
    }
}
