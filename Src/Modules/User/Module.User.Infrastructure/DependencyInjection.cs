using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Module.User.Application.Common.Abstractions;
using Module.User.Application.Features.Approvals.Abstractions;
using Module.User.Application.Features.Approvals.Services;
using Module.User.Application.Features.Authentication.Services;
using Module.User.Application.Features.ChildProfiles.Abstractions;
using Module.User.Application.Features.ChildProfiles.Services;
using Module.User.Infrastructure.Email;
using Module.User.Infrastructure.Authentication.Services;
using Module.User.Infrastructure.Authentication.Settings;
using Module.User.Infrastructure.Persistence;
using Module.User.Infrastructure.Persistence.Repositories;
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

        services
            .AddIdentityCore<UserEntity>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 8;
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<UserDbContext>()
            .AddDefaultTokenProviders();

        // Configuration options
        services.Configure<JwtSettings>(
            configuration.GetSection(JwtSettings.SectionName));
        services.Configure<PasswordResetSettings>(
            configuration.GetSection(PasswordResetSettings.SectionName));
        services.Configure<EmailSettings>(
            configuration.GetSection(EmailSettings.SectionName));

        // Authentication & email services
        services.AddSingleton<JwtTokenGenerator>();
        services.AddScoped<IEmailSender, SmtpEmailSender>();
        services.AddScoped<IAuthService, AuthService>();

        // Persistence repositories
        services.AddScoped(typeof(IRepository<>), typeof(EfRepository<>));
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IParentApprovalRepository, ParentApprovalRepository>();
        services.AddScoped<IChildProfileRepository, ChildProfileRepository>();

        // Application feature services
        services.AddScoped<IParentApprovalService, ParentApprovalService>();
        services.AddScoped<IChildProfileService, ChildProfileService>();

        return services;
    }
}
