using FileServe1.Server;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

// Compresión de respuestas (gzip/brotli) para el JSON de la API.
builder.Services.AddResponseCompression(o => o.EnableForHttps = true);

var cadena = builder.Configuration.GetConnectionString("Default");

builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseMySql(cadena, new MariaDbServerVersion(new Version(10, 4, 32))));

var app = builder.Build();

// Diagnóstico: tiempo de cada petición en el encabezado Server-Timing.
app.Use(async (ctx, next) =>
{
    var sw = System.Diagnostics.Stopwatch.StartNew();
    ctx.Response.OnStarting(() =>
    {
        ctx.Response.Headers["Server-Timing"] = $"app;dur={sw.ElapsedMilliseconds}";
        return Task.CompletedTask;
    });
    await next();
});

app.UseResponseCompression();

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.MapFallbackToFile("/index.html");

app.Run();