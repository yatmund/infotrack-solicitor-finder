using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace InfoTrack.Infrastructure.Persistence;

/// <summary>
/// Design-time factory used by <c>dotnet ef</c> to build the context for migrations.
/// The connection string is never opened at design time, so a placeholder is sufficient.
/// </summary>
public sealed class SolicitorDbContextFactory : IDesignTimeDbContextFactory<SolicitorDbContext>
{
    public SolicitorDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<SolicitorDbContext>()
            .UseNpgsql("Host=localhost;Database=solicitors;Username=postgres;Password=postgres")
            .Options;

        return new SolicitorDbContext(options);
    }
}
