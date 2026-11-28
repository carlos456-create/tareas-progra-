using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace AutoTaller.Datos;

/// <summary>
/// Usado solo por las herramientas de diseño (dotnet ef) para generar migraciones.
/// En ejecución, la cadena de conexión viene de la configuración del proyecto Web.
/// </summary>
public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var cadena = Environment.GetEnvironmentVariable("AUTOTALLER_CONNECTION")
            ?? "Server=localhost;Database=AutoTallerIdentidadDB;Trusted_Connection=True;TrustServerCertificate=True";

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(cadena)
            .Options;
        return new AppDbContext(options);
    }
}
