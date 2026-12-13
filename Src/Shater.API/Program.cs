using Module.User.PublicAPI;
using Shater.API.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddApiControllers()
    .AddUserModule(builder.Configuration)
    .AddJwtAuthentication(builder.Configuration)
    .AddFrontendCors(builder.Configuration)
    .AddReverseProxyHeaders()
    .AddSwaggerDocumentation();

var app = builder.Build();

app.UseShaterPipeline();

app.Run();

public partial class Program;
