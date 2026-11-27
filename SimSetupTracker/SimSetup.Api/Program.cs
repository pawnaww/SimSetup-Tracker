using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using SimSetup.Api.Data;

var builder = WebApplication.CreateBuilder(args);

const string BlazorCorsPolicy = "AllowBlazorWasm";

// 1. Configure CORS for Blazor WebAssembly frontend
builder.Services.AddCors(options =>
{
    options.AddPolicy(BlazorCorsPolicy, policy =>
    {
        if (builder.Environment.IsDevelopment())
        {
            policy.SetIsOriginAllowed(origin =>
                    Uri.TryCreate(origin, UriKind.Absolute, out var uri) && uri.IsLoopback)
                .AllowAnyHeader()
                .AllowAnyMethod();
        }
        else
        {
            policy.WithOrigins(
                    "https://localhost:7090",
                    "http://localhost:5058",
                    "https://localhost:7199",
                    "http://localhost:5021",
                    "https://localhost:7001",
                    "http://localhost:5001",
                    "http://localhost:5100",
                    "https://localhost:7100"
                )
                .AllowAnyHeader()
                .AllowAnyMethod();
        }
    });
});

// Resolve relative SQLite database path against ContentRootPath so working directory never splits the DB
var rawConnectionString = builder.Configuration.GetConnectionString("DefaultConnection")
                          ?? "Data Source=simsetuptracker.db";
var sqliteCsb = new SqliteConnectionStringBuilder(rawConnectionString);
if (!string.IsNullOrWhiteSpace(sqliteCsb.DataSource)
    && !sqliteCsb.DataSource.Equals(":memory:", StringComparison.OrdinalIgnoreCase)
    && !Path.IsPathRooted(sqliteCsb.DataSource))
{
    sqliteCsb.DataSource = Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, sqliteCsb.DataSource));
}

var dbDirectory = Path.GetDirectoryName(sqliteCsb.DataSource);
if (!string.IsNullOrEmpty(dbDirectory))
{
    Directory.CreateDirectory(dbDirectory);
}

// Controllers & EF Core SQLite
builder.Services.AddControllers();
builder.Services.AddSingleton<SqliteConnectionInterceptor>();
builder.Services.AddDbContext<AppDbContext>((sp, options) =>
    options.UseSqlite(sqliteCsb.ConnectionString)
        .AddInterceptors(sp.GetRequiredService<SqliteConnectionInterceptor>()));

// Swagger / OpenAPI
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "SimSetup Tracker API",
        Version = "v1",
        Description = "Web API dla graczy simracingowych do zarządzania setupami samochodów i analizy czasów okrążeń."
    });
});

var app = builder.Build();

// Pipeline configuration
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "SimSetup Tracker API v1");
        options.RoutePrefix = string.Empty;
    });
}

app.UseHttpsRedirection();

// 2. Enable CORS before Authorization & MapControllers
app.UseCors(BlazorCorsPolicy);

app.UseAuthorization();
app.MapControllers();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    await DbInitializer.InitializeAsync(db, logger);
}

app.Run();
