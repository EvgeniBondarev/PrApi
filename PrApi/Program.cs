using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using PrApi.Data;
using PrApi.Features.Lookups;
using PrApi.Features.Ozon;
using PrApi.Features.Products;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration
    .AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true)
    .AddJsonFile("appsettings.Development.local.json", optional: true, reloadOnChange: true);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "PrApi API для MNK",
        Version = "v1",
        Description = "REST API для работы с базами MNK и ST2: поиск товаров, справочники и Ozon-ветка."
    });
    options.EnableAnnotations();
});
builder.Services.AddProblemDetails();
builder.Services.AddMemoryCache();

var connectionString = builder.Configuration.GetConnectionString("Mnk")
    ?? throw new InvalidOperationException("Connection string 'Mnk' is not configured.");
var st2ConnectionString = builder.Configuration.GetConnectionString("St2")
    ?? throw new InvalidOperationException("Connection string 'St2' is not configured.");

builder.Services.AddDbContext<MnkDbContext>(options =>
{
    options.UseMySql(
        connectionString,
        ServerVersion.AutoDetect(connectionString),
        mysqlOptions => mysqlOptions.EnableRetryOnFailure(3));
    options.UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking);
});

builder.Services.AddDbContext<St2DbContext>(options =>
{
    options.UseMySql(
        st2ConnectionString,
        ServerVersion.AutoDetect(st2ConnectionString),
        mysqlOptions => mysqlOptions.EnableRetryOnFailure(3));
    options.UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking);
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var exception = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>()?.Error;

        if (exception is BadHttpRequestException badRequestException)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsJsonAsync(new
            {
                type = "https://httpstatuses.com/400",
                title = "Invalid request.",
                status = 400,
                detail = badRequestException.Message
            });
            return;
        }

        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await context.Response.WriteAsJsonAsync(new
        {
            type = "https://httpstatuses.com/500",
            title = "Internal server error.",
            status = 500,
            detail = app.Environment.IsDevelopment()
                ? exception?.Message
                : "Unexpected error occurred."
        });
    });
});

var mnk = app.MapGroup("/api/mnk")
    .WithTags("MNK");
var ozon = app.MapGroup("/api/ozon")
    .WithTags("Ozon ST2");

mnk.MapMnkProductEndpoints();
mnk.MapMnkLookupEndpoints();
ozon.MapOzonEndpoints();

app.Run();