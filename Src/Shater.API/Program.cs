
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Module.User.Infrastructure.Authentication;
using Module.User.PublicAPI;

var builder = WebApplication.CreateBuilder(args);

// Register User Module
builder.Services.AddUserModule(builder.Configuration);

// Read JWT settings
var jwtSection = builder.Configuration.GetSection(JwtOptions.SectionName);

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
            ValidateIssuer = true,
            ValidIssuer = issuer,

            ValidateAudience = true,
            ValidAudience = audience,

            ValidateLifetime = true,

            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(secretKey)),

            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });

// Configure Authorization
builder.Services.AddAuthorization();

var app = builder.Build();

// Middleware order matters
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/", () => "Hello World!");

app.MapUserModule();

app.Run();
