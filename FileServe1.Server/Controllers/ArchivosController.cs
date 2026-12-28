using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Net.Http.Headers;

namespace FileServe1.Server.Controllers;

[ApiController]
[Route("api/archivos")]
public class ArchivosController(
    AppDbContext db,
    IWebHostEnvironment env,
    ILogger<ArchivosController> log) : ControllerBase
{
    private string Carpeta => Path.Combine(env.ContentRootPath, "Archivos");

    // El cliente solo conoce el Id interno; nunca ve ni envía rutas del disco.
    [HttpGet]
    public async Task<IActionResult> Listar() =>
        Ok(await db.Archivos
            .AsNoTracking()
            .OrderByDescending(a => a.Id)
            .Select(a => new { a.Id, a.Nombre, a.Tamano, a.FechaSubida })
            .ToListAsync());

    [HttpPost]
    [RequestSizeLimit(10_000_000)]
    public async Task<IActionResult> Subir(IFormFile archivo)
    {
        if (archivo.Length == 0) return BadRequest("Archivo vacío");

        // El nombre original solo se usa para mostrarlo, ya limpio (sin carpetas).
        var nombreVisible = RutasSeguras.NombreVisible(archivo.FileName);

        // El nombre en disco lo genera el servidor: GUID + extensión validada.
        var guardado = Guid.NewGuid().ToString("N") + RutasSeguras.ExtensionSegura(nombreVisible);

        // Defensa en profundidad: aunque el nombre es nuestro, se valida igual.
        var ruta = RutasSeguras.Resolver(Carpeta, guardado);
        if (ruta is null) return BadRequest("Nombre de archivo no válido");

        Directory.CreateDirectory(Carpeta);
        await using (var destino = System.IO.File.Create(ruta))
            await archivo.CopyToAsync(destino);

        // El tipo de contenido también viene del cliente: se valida su formato.
        var tipo = MediaTypeHeaderValue.TryParse(archivo.ContentType, out var t)
                   && !string.IsNullOrEmpty(t.MediaType.Value)
            ? t.MediaType.Value
            : "application/octet-stream";

        db.Archivos.Add(new Archivo
        {
            Nombre = nombreVisible,
            NombreGuardado = guardado,
            TipoContenido = tipo,
            Tamano = archivo.Length
        });
        await db.SaveChangesAsync();
        return Ok();
    }

    // {id:int}: cualquier cosa que no sea un número (por ejemplo "../../x") da 404.
    [HttpGet("{id:int}/descargar")]
    public async Task<IActionResult> Descargar(int id)
    {
        var a = await db.Archivos
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new { x.Nombre, x.NombreGuardado, x.TipoContenido })
            .FirstOrDefaultAsync();
        if (a is null) return NotFound();

        // El identificador interno (Id) se traduce a una ruta real solo aquí,
        // y solo si la ruta normalizada sigue dentro de la carpeta permitida.
        var ruta = RutasSeguras.Resolver(Carpeta, a.NombreGuardado);
        if (ruta is null)
        {
            // Se registra el Id, nunca la ruta ni el nombre que se intentó usar.
            log.LogWarning("Ruta no permitida bloqueada al descargar el archivo {Id}", id);
            return NotFound();
        }

        var info = new FileInfo(ruta);
        if (!info.Exists) return NotFound();

        var modificado = new DateTimeOffset(info.LastWriteTimeUtc);
        var etag = new EntityTagHeaderValue($"\"{info.Length:x}-{info.LastWriteTimeUtc.Ticks:x}\"");

        Response.Headers.CacheControl = "private, max-age=3600";

        return PhysicalFile(info.FullName, a.TipoContenido, RutasSeguras.NombreVisible(a.Nombre),
            modificado, etag, enableRangeProcessing: true);
    }
}