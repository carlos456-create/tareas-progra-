using AutoTaller.Datos.Entidades;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace AutoTaller.Datos;

/// <summary>
/// Contexto de EF Core. Las tablas AspNetUsers, AspNetRoles, AspNetUserRoles, etc.
/// las define IdentityDbContext.
/// </summary>
public class AppDbContext : IdentityDbContext<UsuarioAplicacion>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<UsuarioAplicacion>(u =>
        {
            u.Property(x => x.NombreCompleto).HasMaxLength(100).IsRequired();
            u.Property(x => x.Habilitado).HasDefaultValue(true);
            // Correo único a nivel de base de datos (además de la validación de Identity).
            u.HasIndex(x => x.NormalizedEmail).IsUnique().HasFilter("[NormalizedEmail] IS NOT NULL");
        });
    }
}
