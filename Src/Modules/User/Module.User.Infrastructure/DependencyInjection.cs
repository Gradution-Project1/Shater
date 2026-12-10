
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Module.User.Application.Authentication.Services;
using Module.User.Application.Common.Abstractions;
using Module.User.Application.Features.Approvals.Abstractions;
using Module.User.Application.Features.Approvals.Services;
using Module.User.Application.Features.ChildProfiles.Abstractions;
using Module.User.Application.Features.ChildProfiles.Services;
using Module.User.Infrastructure.Approvals.Repositories;
using Module.User.Infrastructure.Authentication.Services;
using Module.User.Infrastructure.Authentication.Settings;
using Module.User.Infrastructure.ChildProfiles.Repositories;
using Module.User.Infrastructure.Common;
using Module.User.Infrastructure.Email.Services;
using Module.User.Infrastructure.Email.Settings;
using Module.User.Infrastructure.Persistence;
using Module.User.Infrastructure.Users.Repositories;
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

        // Existing teammate authentication settings
        services.Configure<JwtSettings>(
            configuration.GetSection(JwtSettings.SectionName));

        // Your authentication settings
        services.Configure<Module.User.Infrastructure.Authentication.Settings.JwtSettings>(
            configuration.GetSection("Jwt"));

        services.Configure<Module.User.Infrastructure.Authentication.Settings.PasswordResetSettings>(
            configuration.GetSection("PasswordReset"));

        services.AddScoped<
            Module.User.Infrastructure.Authentication.Services.JwtTokenGenerator>();

        services.AddScoped<
            Module.User.Application.Authentication.Services.IAuthService,
            Module.User.Infrastructure.Authentication.Services.AuthService>();

        // Email service
        services.Configure<EmailSettings>(
            configuration.GetSection(EmailSettings.SectionName));

        services.AddSingleton<JwtTokenGenerator>();
        services.AddScoped<IEmailSender, SmtpEmailSender>();

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped(typeof(IRepository<>), typeof(EfRepository<>));
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IParentApprovalRepository, ParentApprovalRepository>();
        services.AddScoped<IParentApprovalService, ParentApprovalService>();
        services.AddScoped<IChildProfileRepository, ChildProfileRepository>();
        services.AddScoped<IChildProfileService, ChildProfileService>();

        return services;
    }
}