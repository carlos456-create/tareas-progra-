using AutoTaller.Datos;
using AutoTaller.Datos.Entidades;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AutoTaller.Negocio.Servicios;

/// <summary>Datos del administrador inicial. Se leen de User Secrets / variables de entorno.</summary>
public class OpcionesAdminInicial
{
    public const string Seccion = "AdminInicial";
    public string? Email { get; set; }
    public string? Contrasena { get; set; }
    public string Nombre { get; set; } = "Administrador del sistema";
}

/// <summary>
/// Inicialización controlada (seeding): aplica migraciones, crea los roles y el
/// administrador inicial. Es la ÚNICA vía por la que se crea un Administrador sin otro administrador.
/// </summary>
public class InicializadorIdentidad
{
    private readonly AppDbContext _db;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly UserManager<UsuarioAplicacion> _userManager;
    private readonly OpcionesAdminInicial _opciones;
    private readonly ILogger<InicializadorIdentidad> _logger;

    public InicializadorIdentidad(
        AppDbContext db,
        RoleManager<IdentityRole> roleManager,
        UserManager<UsuarioAplicacion> userManager,
        IOptions<OpcionesAdminInicial> opciones,
        ILogger<InicializadorIdentidad> logger)
    {
        _db = db;
        _roleManager = roleManager;
        _userManager = userManager;
        _opciones = opciones.Value;
        _logger = logger;
    }

    public async Task InicializarAsync()
    {
        await _db.Database.MigrateAsync();

        foreach (var rol in Roles.Todos)
        {
            if (!await _roleManager.RoleExistsAsync(rol))
                await _roleManager.CreateAsync(new IdentityRole(rol));
        }

        if (string.IsNullOrWhiteSpace(_opciones.Email) || string.IsNullOrWhiteSpace(_opciones.Contrasena))
        {
            _logger.LogWarning("No se configuró AdminInicial:Email / AdminInicial:Contrasena (User Secrets). No se creó el administrador inicial.");
            return;
        }

        if (await _userManager.FindByEmailAsync(_opciones.Email) is not null)
            return; // ya existe: no se modifica

        var admin = new UsuarioAplicacion
        {
            UserName = _opciones.Email,
            Email = _opciones.Email,
            EmailConfirmed = true,
            NombreCompleto = _opciones.Nombre,
            Habilitado = true
        };

        var creado = await _userManager.CreateAsync(admin, _opciones.Contrasena);
        if (!creado.Succeeded)
        {
            _logger.LogError("No se pudo crear el administrador inicial: {Errores}", string.Join("; ", creado.Errores()));
            return;
        }

        await _userManager.AddToRoleAsync(admin, Roles.Administrador);
        _logger.LogInformation("Administrador inicial creado: {Email}", _opciones.Email);
    }
}
