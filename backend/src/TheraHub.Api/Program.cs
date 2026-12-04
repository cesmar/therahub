using System.Globalization;
using FluentValidation;
using TheraHub.Api.ExceptionHandling;
using TheraHub.Application;
using TheraHub.Infrastructure;
using TheraHub.Infrastructure.Development;

// FluentValidation messages in Spanish. Set once at startup.
ValidatorOptions.Global.LanguageManager.Culture = new CultureInfo("es");

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration, builder.Environment);

var app = builder.Build();

// Development only: load the dev user once, before the app starts serving requests.
if (app.Environment.IsDevelopment())
{
    await app.Services.LoadDevUserAsync(app.Configuration);
}

// Must be the first middleware so it catches exceptions from everything after it.
app.UseExceptionHandler();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
