
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Module.User.Infrastructure.Authentication.Settings;
using Module.User.PublicAPI;
using Module.User.PublicAPI.Controllers;

var builder = WebApplication.CreateBuilder(args);

// Register Controllers
builder.Services
    .AddControllers()
    .AddApplicationPart(typeof(AuthController).Assembly);

// Register User Module
builder.Services.AddUserModule(builder.Configuration);

// Read JWT settings
var jwtSection = builder.Configuration.GetSection(JwtSettings.SectionName);

var issuer = jwtSection["Issuer"];
var audience = jwtSection["Audience"];
var secretKey = jwtSection["SecretKey"];

if (string.IsNullOrWhiteSpace(issuer) ||
    string.IsNullOrWhiteSpace(audience) ||
    string.IsNullOrWhiteSpace(secretKey))
{
    throw new InvalidOperationException(
        "JWT configuration is missing. Check appsettings.json and User Secrets.");
}

// Configure JWT Authentication
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(secretKey)),

            ValidateIssuer = true,
            ValidIssuer = issuer,

            ValidateAudience = true,
            ValidAudience = audience,

            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });

// Ensure JWT Bearer is the default authentication scheme
builder.Services.Configure<AuthenticationOptions>(options =>
{
    options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
});

builder.Services.AddAuthorization();

// CORS for browser-based clients (Flutter Web / React). The mobile app does
// not need it, but enabling it keeps the API usable from any frontend origin.
// Set Cors:AllowedOrigins to restrict access later; an empty list allows all.
var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? Array.Empty<string>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        if (allowedOrigins.Length == 0)
        {
            policy.AllowAnyOrigin();
        }
        else
        {
            policy.WithOrigins(allowedOrigins);
        }

        policy.AllowAnyHeader().AllowAnyMethod();
    });
});

// Honour the scheme and client IP forwarded by the IIS reverse proxy
// (required for HTTPS detection and for audit fields such as the approval IP).
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders =
        ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;

    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

// Configure Swagger
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Shater API",
        Version = "v1"
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter your JWT Access Token"
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// Must run before anything that inspects the request scheme or client IP.
app.UseForwardedHeaders();

// Swagger is enabled in every environment so the deployed API can be explored
// during the course demo (the public URL is documented in docs/deployment).
app.UseSwagger();
app.UseSwaggerUI();

// Allow browser clients (Flutter Web / React) to call the API.
app.UseCors("Frontend");

// Enforce per-endpoint rate limits (runs after ForwardedHeaders so client IP is accurate).
app.UseRateLimiter();

// Authentication and Authorization
app.UseAuthentication();
app.UseAuthorization();

// Map endpoints
app.MapControllers();

app.MapGet("/", () => "Shater API is running");

app.Run();
