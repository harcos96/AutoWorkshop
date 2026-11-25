using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace AutoWorkshop.Api.Data;

/// <summary>
/// Design-time factory enabling EF Core CLI migration commands without booting the web host.
/// </summary>
public sealed class WorkshopDbContextFactory : IDesignTimeDbContextFactory<WorkshopDbContext>
{
    public WorkshopDbContext CreateDbContext(string[] args)
    {
        IConfigurationRoot configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .Build();

        string connectionString =
            configuration.GetConnectionString("WorkshopDb")
            ?? "Data Source=autoworkshop.db";

        DbContextOptionsBuilder<WorkshopDbContext> optionsBuilder = new();
        optionsBuilder.UseSqlite(connectionString);

        return new WorkshopDbContext(optionsBuilder.Options);
    }
}
