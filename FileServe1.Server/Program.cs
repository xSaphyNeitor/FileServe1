using FileServe1.Server;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

var cadena = builder.Configuration.GetConnectionString("Default");

builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseMySql(cadena, new MariaDbServerVersion(new Version(10, 4, 32))));

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.MapFallbackToFile("/index.html");

app.Run();