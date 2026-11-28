using Module.User.PublicAPI;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddUserModule(builder.Configuration);

var app = builder.Build();

app.MapGet("/", () => "Hello World!");

app.Run();