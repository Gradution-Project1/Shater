
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Module.User.Application.Interfaces.Services;
using Module.User.Infrastructure.Persistence;
using Module.User.Infrastructure.Services;
using Module.User.Infrastructure.Settings;
using UserEntity = Module.User.Domain.Models.User;

namespace Module.User.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddUserInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        
        services.AddDbContext<UserDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("DefaultConnection"),
                sql => sql.MigrationsHistoryTable(
                    "__EFMigrationsHistory", "user")));

        services.AddIdentity<UserEntity, IdentityRole<Guid>>(options =>
        {
            options.User.RequireUniqueEmail = true;
            options.Password.RequiredLength = 8;
        })
        .AddEntityFrameworkStores<UserDbContext>()
        .AddDefaultTokenProviders();

        
        services.Configure<JwtSettings>(
            configuration.GetSection("Jwt"));

        services.AddScoped<IAuthService, AuthService>();
        services.Configure<EmailSettings>(
    configuration.GetSection("EmailSettings"));

services.AddScoped<IEmailService, EmailService>();

        return services;
    }
}
