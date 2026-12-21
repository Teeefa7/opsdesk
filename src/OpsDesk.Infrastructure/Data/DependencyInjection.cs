using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpsDesk.Infrastructure.Reports;

namespace OpsDesk.Infrastructure.Data;

public static class DependencyInjection
{
    /// <summary>Database:Provider = "SqlServer" (default) or "Sqlite" for a zero-setup local demo.</summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        var provider = config["Database:Provider"] ?? "SqlServer";
        services.AddDbContext<AppDbContext>(o =>
        {
            if (provider.Equals("Sqlite", StringComparison.OrdinalIgnoreCase))
                o.UseSqlite(config.GetConnectionString("Sqlite") ?? "Data Source=opsdesk.db");
            else
                o.UseSqlServer(config.GetConnectionString("SqlServer"));
        });
        services.AddIdentityCore<AppUser>(o =>
            {
                o.Password.RequiredLength = 8;
                o.User.RequireUniqueEmail = true;
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<AppDbContext>();
        services.AddScoped<ReportService>();
        return services;
    }
}
