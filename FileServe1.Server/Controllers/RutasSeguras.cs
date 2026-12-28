namespace FileServe1.Server;

/// <summary>
/// Utilidades para que ninguna ruta del disco dependa de datos que escribe el usuario.
/// - El usuario nunca elige dónde se guarda un archivo.
/// - Toda ruta se normaliza y se comprueba que siga dentro de la carpeta permitida.
/// </summary>
public static class RutasSeguras
{
    private const int MaxExtension = 10;
    private const int MaxNombreVisible = 150;

    /// <summary>
    /// Nombre para mostrar: sin carpetas (ni con "/" ni con "\"), sin caracteres de control
    /// ni caracteres inválidos. "../../etc/passwd" se convierte en "passwd".
    /// </summary>
    public static string NombreVisible(string? nombreOriginal)
    {
        if (string.IsNullOrWhiteSpace(nombreOriginal)) return "archivo";

        // Las dos barras cuentan como separador, sin importar el sistema operativo.
        var soloNombre = nombreOriginal.Replace('\\', '/').Split('/').Last();

        var limpio = new string(soloNombre.Where(c => !char.IsControl(c)).ToArray());
        limpio = string.Concat(limpio.Split(Path.GetInvalidFileNameChars()))
            .Trim()
            .TrimEnd('.', ' ');

        if (limpio is "" or "." or "..") return "archivo";

        return limpio.Length > MaxNombreVisible ? limpio[^MaxNombreVisible..] : limpio;
    }

    /// <summary>
    /// Extensión en minúsculas, solo letras y números y de largo limitado (".pdf").
    /// Si no cumple, devuelve "" (el archivo se guarda sin extensión).
    /// </summary>
    public static string ExtensionSegura(string? nombreOriginal)
    {
        var ext = Path.GetExtension(NombreVisible(nombreOriginal)).ToLowerInvariant();

        if (ext.Length < 2 || ext.Length > MaxExtension) return "";

        return ext.Skip(1).All(char.IsAsciiLetterOrDigit) ? ext : "";
    }

    /// <summary>
    /// Convierte un nombre guardado en una ruta completa SOLO si, una vez normalizada,
    /// queda dentro de <paramref name="carpetaBase"/>. Si no, devuelve null.
    /// </summary>
    public static string? Resolver(string carpetaBase, string? nombreGuardado)
    {
        if (string.IsNullOrWhiteSpace(nombreGuardado)) return null;

        // 1) Debe ser un nombre de archivo simple: sin separadores, sin ":" ni "\0".
        if (nombreGuardado.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return null;
        if (nombreGuardado.Contains('\\') || nombreGuardado.Contains('/')) return null;
        if (nombreGuardado != Path.GetFileName(nombreGuardado)) return null;

        // 2) Normalización: GetFullPath resuelve "..", "." y rutas mezcladas.
        var baseCompleta = Path.TrimEndingDirectorySeparator(Path.GetFullPath(carpetaBase))
                           + Path.DirectorySeparatorChar;
        var completa = Path.GetFullPath(Path.Combine(baseCompleta, nombreGuardado));

        // 3) El resultado tiene que seguir dentro de la carpeta permitida.
        var comparacion = OperatingSystem.IsWindows()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;

        return completa.StartsWith(baseCompleta, comparacion) ? completa : null;
    }
}