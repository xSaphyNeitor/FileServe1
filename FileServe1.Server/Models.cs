using Microsoft.EntityFrameworkCore;

namespace FileServe1.Server;

public class Archivo
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string NombreGuardado { get; set; } = "";
    public string TipoContenido { get; set; } = "";
    public long Tamano { get; set; }
    public DateTime FechaSubida { get; set; } = DateTime.UtcNow;
}

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Archivo> Archivos => Set<Archivo>();
}