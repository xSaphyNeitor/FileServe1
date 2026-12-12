using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FileServe1.Server.Controllers;

[ApiController]
[Route("api/archivos")]
public class ArchivosController(AppDbContext db, IWebHostEnvironment env) : ControllerBase
{
    private string Carpeta => Path.Combine(env.ContentRootPath, "Archivos");

    [HttpGet]
    public async Task<IActionResult> Listar() =>
        Ok(await db.Archivos
            .Select(a => new { a.Id, a.Nombre, a.Tamano })
            .ToListAsync());

    [HttpPost]
    [RequestSizeLimit(10_000_000)]
    public async Task<IActionResult> Subir(IFormFile archivo)
    {
        if (archivo.Length == 0) return BadRequest("Archivo vacío");

        Directory.CreateDirectory(Carpeta);
        var guardado = Guid.NewGuid() + Path.GetExtension(archivo.FileName);

        await using (var destino = System.IO.File.Create(Path.Combine(Carpeta, guardado)))
            await archivo.CopyToAsync(destino);

        db.Archivos.Add(new Archivo
        {
            Nombre = Path.GetFileName(archivo.FileName),
            NombreGuardado = guardado,
            TipoContenido = archivo.ContentType ?? "application/octet-stream",
            Tamano = archivo.Length
        });
        await db.SaveChangesAsync();
        return Ok();
    }

    [HttpGet("{id}/descargar")]
    public async Task<IActionResult> Descargar(int id)
    {
        var a = await db.Archivos.FindAsync(id);
        if (a is null) return NotFound();

        var ruta = Path.Combine(Carpeta, a.NombreGuardado);
        if (!System.IO.File.Exists(ruta)) return NotFound();

        return PhysicalFile(ruta, a.TipoContenido, a.Nombre);
    }
}