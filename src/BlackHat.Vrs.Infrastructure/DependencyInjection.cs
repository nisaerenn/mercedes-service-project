using BlackHat.Vrs.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BlackHat.Vrs.Infrastructure;

// DependencyInjection, Infrastructure katmanındaki servis ve DbContext kayıtlarını merkezi olarak yapar.
// API ve Web projeleri bu extension metotlarıyla aynı servis yapılandırmasını kullanır.
public static class DependencyInjection
{
    // EF Core, JWT options, repository ve uygulama servislerini DI container'a ekler.
    // Program.cs dosyalarında altyapı bağımlılıklarını tek satırla kurmak için kullanılır.
    public static IServiceCollection AddVrsInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Server=(localdb)\\MSSQLLocalDB;Database=BlackHatVrsDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";

        services.Configure<JwtOptions>(options =>
        {
            options.Issuer = configuration["Jwt:Issuer"] ?? options.Issuer;
            options.Audience = configuration["Jwt:Audience"] ?? options.Audience;
            options.SigningKey = configuration["Jwt:SigningKey"] ?? options.SigningKey;
            if (int.TryParse(configuration["Jwt:ExpiresMinutes"], out var expiresMinutes))
            {
                options.ExpiresMinutes = expiresMinutes;
            }
        });
        services.AddDbContext<VrsDbContext>(options => options.UseSqlServer(connectionString));

        services.AddScoped(typeof(IRepository<>), typeof(EfRepository<>));
        services.AddScoped<IUnitOfWork, EfUnitOfWork>();
        services.AddSingleton<IPasswordService, PasswordService>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IVehicleService, VehicleService>();
        services.AddScoped<IVehicleModelService, VehicleModelService>();
        services.AddScoped<IAppointmentService, AppointmentService>();
        services.AddScoped<IWorkOrderService, WorkOrderWorkflowService>();
        services.AddScoped<IServiceCatalogService, ServiceCatalogService>();
        services.AddScoped<ISparePartService, SparePartService>();
        services.AddScoped<IInvoiceService, InvoiceService>();
        services.AddScoped<IReportService, ReportService>();

        return services;
    }

    // Uygulama başlangıcında migrationları uygular ve demo seed verisini hazırlar.
    // Development ortamında Web ve API projeleri tarafından çağrılır.
    public static async Task InitializeVrsDatabaseAsync(this IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<VrsDbContext>();
        await dbContext.Database.MigrateAsync();
        var passwordService = scope.ServiceProvider.GetRequiredService<IPasswordService>();
        await VrsDataSeeder.SeedAsync(dbContext, passwordService);
    }
}
